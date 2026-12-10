using Microsoft.AspNetCore.Http.Features;

namespace Twin.Web.Api;

/// <summary>Thrown by <see cref="LimitedReadStream"/> when the body being read is over the limit.</summary>
internal sealed class RequestBodyTooLargeException() : IOException("The request body is over the limit.");

/// <summary>
/// The request body as the application reads it: it counts the bytes that actually arrive (whatever the client declared) and
/// stops with <see cref="RequestBodyTooLargeException"/> as soon as one byte over the limit shows up. It never reads further.
/// </summary>
internal sealed class LimitedReadStream(Stream inner, long maxBytes, HttpContext context) : Stream
{
    private long _total;

    public bool Exceeded { get; private set; }

    /// <summary>The exception the server threw when a read of the body itself failed (a broken chunk framing, a reset connection); null while no read has failed. Spec 0020.</summary>
    public Exception? ReadFailure { get; private set; }

    public override bool CanRead => true;

    public override bool CanSeek => false;

    public override bool CanWrite => false;

    public override long Length => throw new NotSupportedException();

    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        var remaining = maxBytes - _total;
        int read;
        try
        {
            read = await inner.ReadAsync(buffer[..SliceLength(buffer.Length, remaining)], cancellationToken);
        }
        catch (Exception exception) when (Remember(exception))
        {
            throw;
        }

        return Count(read, remaining);
    }

    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
        ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

    public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

    public override int Read(Span<byte> buffer)
    {
        var remaining = maxBytes - _total;
        int read;
        try
        {
            read = inner.Read(buffer[..SliceLength(buffer.Length, remaining)]);
        }
        catch (Exception exception) when (Remember(exception))
        {
            throw;
        }

        return Count(read, remaining);
    }

    public override void Flush()
    {
    }

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    /// <summary>One byte more than what is left, so an excess shows up, but never more than the buffer (and never an overflow for a huge limit).</summary>
    private static int SliceLength(int bufferLength, long remaining) => remaining >= bufferLength ? bufferLength : (int)remaining + 1;

    /// <summary>Notes the failure of a read of the underlying body and lets it go on (an exception filter that never catches).</summary>
    private bool Remember(Exception exception)
    {
        if (exception is not OperationCanceledException)
        {
            ReadFailure = exception;
        }

        return false;
    }

    private int Count(int read, long remaining)
    {
        _total += read;
        context.Items[RequestBodyLimit.BytesReadKey] = _total;
        if (read > remaining)
        {
            Exceeded = true;
            throw new RequestBodyTooLargeException();
        }

        return read;
    }
}

/// <summary>One request body limit for every <c>/api</c> request (spec 0012), applied before sign-in and the CSRF check.</summary>
internal static class RequestBodyLimit
{
    /// <summary>The request item that holds the number of body bytes read so far (a test reads it to prove reading stops at the limit).</summary>
    public const string BytesReadKey = "Twin.RequestBodyBytesRead";

    public static void UseRequestBodyLimit(this WebApplication app, long maxBytes) =>
        app.Use(async (context, next) =>
        {
            if (!context.Request.Path.StartsWithSegments("/api"))
            {
                await next();
                return;
            }

            // Second line of defence: the server's own limit. Kestrel counts the raw bytes of a chunked body, framing included (up to six
            // bytes of framing per data byte), so its ceiling sits well above the limit and the exact count stays ours. Not every host has this feature.
            var feature = context.Features.Get<IHttpMaxRequestBodySizeFeature>();
            if (feature is { IsReadOnly: false })
            {
                feature.MaxRequestBodySize = maxBytes <= (long.MaxValue - 1024) / 8 ? (maxBytes * 8) + 1024 : null;
            }

            // A declared length over the limit is refused without touching the body.
            if (context.Request.ContentLength > maxBytes)
            {
                await RefuseAsync(context);
                return;
            }

            // The declared length is not trusted: what actually arrives is counted.
            var limited = new LimitedReadStream(context.Request.Body, maxBytes, context);
            context.Request.Body = limited;
            try
            {
                await next();
            }
            catch (Exception exception) when (!context.Response.HasStarted && (limited.Exceeded || exception is BadHttpRequestException { StatusCode: StatusCodes.Status413PayloadTooLarge }))
            {
                // The exception text names no body and is not logged: the refusal below is all anyone sees.
                await RefuseAsync(context);
                return;
            }
            catch (Exception exception) when (!context.Response.HasStarted && IsBrokenFraming(exception, limited, context))
            {
                // Spec 0020: a body whose chunked framing is broken is the client's mistake: a 400, not a 500 and not an exception page.
                await RefuseBrokenFramingAsync(context);
                return;
            }

            // The framework may have turned the stopped read into its own status (a 400, or the server's 413) without an exception.
            if ((limited.Exceeded || context.Response.StatusCode == StatusCodes.Status413PayloadTooLarge) && !context.Response.HasStarted)
            {
                await RefuseAsync(context);
            }
        });

    /// <summary>
    /// Only a failure of the body read itself counts (the exception is the one the stream saw, or has it inside): a binding failure of the framework (bad JSON,
    /// a missing parameter) travels through here as a 400 in Development too, but the body was read well, so it stays the framework's own answer (spec 0020, R-3).
    /// The server stops reading a chunked body with a 400 (a chunk size that is not hexadecimal, bytes where the chunk's line end belongs) or, for a chunk size
    /// that does not fit 31 bits, with an <see cref="IOException"/> that has the overflow inside. A client that disappears in the middle of a body fails the
    /// same read (a 400 too), but then the request is aborted and nobody is left to answer: that case is not ours (the exception goes on as it always did).
    /// </summary>
    private static bool IsBrokenFraming(Exception exception, LimitedReadStream limited, HttpContext context) =>
        !context.RequestAborted.IsCancellationRequested
        && limited.ReadFailure is { } failure
        && CameFrom(exception, failure)
        && (failure is BadHttpRequestException { StatusCode: StatusCodes.Status400BadRequest } || failure is IOException { InnerException: OverflowException });

    private static bool CameFrom(Exception exception, Exception failure)
    {
        for (var current = exception; current is not null; current = current.InnerException!)
        {
            if (ReferenceEquals(current, failure))
            {
                return true;
            }
        }

        return false;
    }

    private static Task RefuseBrokenFramingAsync(HttpContext context)
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        return ErrorMessages.RequestBodyInvalid().ExecuteAsync(context);
    }

    private static Task RefuseAsync(HttpContext context)
    {
        context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
        return ErrorMessages.RequestTooLarge().ExecuteAsync(context);
    }
}
