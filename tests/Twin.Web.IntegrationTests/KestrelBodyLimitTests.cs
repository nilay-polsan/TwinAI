using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection;

namespace Twin.Web.IntegrationTests;

/// <summary>
/// The application on a real Kestrel listener (loopback, an assigned port, one shared host for the class), with the test endpoints
/// of spec 0018. The in-process test server of the other tests ignores Kestrel's own limits, so these tests are the only ones that see
/// the server's ceiling and the chunked framing. The test endpoints are added here, in the test project, behind the application's
/// whole pipeline: a request that matches no endpoint falls through to them (only for GET: the fallback route answers other methods
/// with 405, and the fallback authorization policy asks for a session, so the host signs in once and the raw requests carry its cookie).
/// </summary>
public sealed class KestrelHost(PostgresFixture postgres) : IAsyncLifetime
{
    public const string OriginalBodyKey = "Twin.Test.OriginalBody";

    private TwinFactory? _factory;

    public Uri Address { get; private set; } = new("http://127.0.0.1:1/");

    public string Cookie { get; private set; } = "";

    /// <summary>The body bytes the application's counting stream read per request (key: the X-Probe header), and the bytes the test endpoint read itself (key + ":own").</summary>
    public ConcurrentDictionary<string, long> Reads { get; } = new();

    /// <summary>What the server saw per request when its answer started (key: the X-Probe header), so a missing count can be explained (spec 0038).</summary>
    public static ConcurrentDictionary<string, string> Traces { get; } = new();

    public async Task InitializeAsync()
    {
        var (factory, cookie) = await StartAsync(postgres, Reads);
        _factory = factory;
        Address = factory.ClientOptions.BaseAddress;
        Cookie = cookie;
    }

    public async Task DisposeAsync()
    {
        if (_factory is not null)
        {
            await _factory.DisposeAsync();
        }
    }

    /// <summary>Starts a host on a real Kestrel listener and signs in; the cookie is what the raw requests carry.</summary>
    public static async Task<(TwinFactory Factory, string Cookie)> StartAsync(PostgresFixture postgres, ConcurrentDictionary<string, long> reads)
    {
        var factory = new TwinFactory(
            await postgres.CreateDatabaseAsync(),
            configureServices: services =>
            {
                services.AddSingleton<IStartupFilter>(new TestEndpoints(reads));
            });
        factory.UseKestrel(0);
        factory.StartServer();
        var login = await new ApiClient(factory.CreateClient()).LoginAsync();
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var cookie = string.Join("; ", login.Headers.GetValues("Set-Cookie").Select(c => c.Split(';')[0]));
        return (factory, cookie);
    }

    private sealed class TestEndpoints(ConcurrentDictionary<string, long> reads) : IStartupFilter
    {
        private static void NoteBytesRead(HttpContext context, ConcurrentDictionary<string, long> reads, string stage)
        {
            if (context.Request.Headers.TryGetValue("X-Probe", out var probe))
            {
                var ceiling = context.Features.Get<IHttpMaxRequestBodySizeFeature>();
                var line = "[" + stage + "] status=" + context.Response.StatusCode
                    + ", countingStreamRecorded=" + context.Items.ContainsKey("Twin.RequestBodyBytesRead")
                    + ", serverBodyCeiling=" + (ceiling?.MaxRequestBodySize?.ToString() ?? "none") + (ceiling is { IsReadOnly: true } ? " (read-only)" : "") + "; ";
                Traces.AddOrUpdate(probe.ToString(), line, (_, before) => before + line);
            }

            if (context.Request.Headers.TryGetValue("X-Probe", out var id) && context.Items.TryGetValue("Twin.RequestBodyBytesRead", out var read) && read is long bytes)
            {
                reads[id.ToString()] = bytes;
            }
        }

        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            // Before the application's pipeline: keep the body stream as the server hands it over (the counting stream is put on top
            // of it later), and, when the request is done, note how many bytes the counting stream read.
            app.Use(async (context, pipeline) =>
            {
                context.Items[OriginalBodyKey] = context.Request.Body;
                // Note the count when the response starts, too: the client can see the response (and the test read the count) before the
                // finally block below has run, and the counting stream has read all it will read by the time a response is written.
                context.Response.OnStarting(() =>
                {
                    NoteBytesRead(context, reads, "response starts");
                    return Task.CompletedTask;
                });
                try
                {
                    await pipeline();
                }
                finally
                {
                    NoteBytesRead(context, reads, "request ends");
                }
            });
            next(app);

            // Behind the whole pipeline (and so behind the body limit middleware): they read the body in the ways spec 0018 has to cover.
            app.Map("/api/_test/raw", branch => branch.Run(async context =>
            {
                // The body as the application reads it: through the counting stream.
                var total = await ReadAllAsync(context.Request.Body);
                await context.Response.WriteAsync("raw " + total);
            }));
            app.Map("/api/_test/reader", branch => branch.Run(async context =>
            {
                // The body through the pipe reader: it must be counted too.
                long total = 0;
                var reader = context.Request.BodyReader;
                while (true)
                {
                    var result = await reader.ReadAsync();
                    total += result.Buffer.Length;
                    reader.AdvanceTo(result.Buffer.End);
                    if (result.IsCompleted)
                    {
                        break;
                    }
                }

                await context.Response.WriteAsync("reader " + total);
            }));
            app.Map("/api/_test/original", branch => branch.Run(async context =>
            {
                // The body straight from the server, past the counting stream: only Kestrel's own ceiling can stop this read.
                var probe = context.Request.Headers["X-Probe"].ToString();
                long total = 0;
                var buffer = new byte[8192];
                var original = (Stream)context.Items[OriginalBodyKey]!;
                try
                {
                    int read;
                    while ((read = await original.ReadAsync(buffer)) > 0)
                    {
                        total += read;
                    }
                }
                finally
                {
                    reads[probe + ":own"] = total;
                }

                await context.Response.WriteAsync("original " + total);
            }));
            app.Map("/api/_test/boom", branch => branch.Run(_ => throw new InvalidOperationException("boom")));
        };

        private static async Task<long> ReadAllAsync(Stream body)
        {
            long total = 0;
            var buffer = new byte[8192];
            int read;
            while ((read = await body.ReadAsync(buffer)) > 0)
            {
                total += read;
            }

            return total;
        }
    }
}

/// <summary>Spec 0018: the body limit on a real Kestrel listener (the ceiling, the chunked framing, the catch around the counting stream).</summary>
[Collection(PostgresCollection.Name)]
[Trait("Category", "Integration")]
public class KestrelBodyLimitTests(PostgresFixture postgres, KestrelHost host) : IClassFixture<KestrelHost>
{
    private const int Limit = 16384;
    private const int Ceiling = (Limit * 8) + 1024;
    private const string Crlf = "\r\n";

    public enum Framing
    {
        Declared,
        Chunked,
    }

    private sealed record RawResponse(int Status, string Text)
    {
        public bool IsRequestTooLarge => Status == 413 && Text.Contains("requestTooLarge");
    }

    /// <summary>
    /// One HTTP/1.1 request over a plain TCP connection, written by hand so the framing is under the test's control (a declared length, or
    /// chunks of a chosen size down to one byte, which costs about six wire bytes per data byte). The body starts with the given prefix and
    /// is filled with the letter a. The response is read while the body is still being written; a write that fails after the server
    /// has answered (it may answer and close early) is not an error, a missing response is.
    /// </summary>
    private static async Task<RawResponse> SendAsync(
        KestrelHost host, string method, string path, Framing framing, long bodyBytes, string prefix = "", int chunkSize = 4096, string? probe = null, bool signedIn = false, bool letTheServerReadFirst = false)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(90));
        using var tcp = new TcpClient { NoDelay = true };
        await tcp.ConnectAsync(IPAddress.Loopback, host.Address.Port, timeout.Token);
        var stream = tcp.GetStream();

        var head = new StringBuilder();
        head.Append(method).Append(' ').Append(path).Append(" HTTP/1.1").Append(Crlf);
        head.Append("Host: 127.0.0.1:").Append(host.Address.Port).Append(Crlf);
        head.Append("Content-Type: application/json").Append(Crlf);
        head.Append("Connection: close").Append(Crlf);
        if (signedIn)
        {
            head.Append("Cookie: ").Append(host.Cookie).Append(Crlf);
        }

        if (probe is not null)
        {
            head.Append("X-Probe: ").Append(probe).Append(Crlf);
        }

        head.Append(framing == Framing.Declared ? "Content-Length: " + bodyBytes + Crlf : "Transfer-Encoding: chunked" + Crlf);
        head.Append(Crlf);

        var answered = 0; // set by the loop below when the first byte of the answer arrives
        var writer = Task.Run(async () =>
        {
            try
            {
                await stream.WriteAsync(Encoding.ASCII.GetBytes(head.ToString()), timeout.Token);
                var data = Encoding.UTF8.GetBytes(prefix);
                long sent = 0;
                var output = new MemoryStream();
                while (sent < bodyBytes)
                {
                    var size = (int)Math.Min(chunkSize, bodyBytes - sent);
                    var chunk = new byte[size];
                    for (var i = 0; i < size; i++)
                    {
                        var position = sent + i;
                        chunk[i] = position < data.Length ? data[position] : (byte)'a';
                    }

                    if (framing == Framing.Chunked)
                    {
                        output.Write(Encoding.ASCII.GetBytes(size.ToString("x") + Crlf));
                        output.Write(chunk);
                        output.Write(Encoding.ASCII.GetBytes(Crlf));
                    }
                    else
                    {
                        output.Write(chunk);
                    }

                    sent += size;
                    if (output.Length >= 65536)
                    {
                        await stream.WriteAsync(output.ToArray(), timeout.Token);
                        output.SetLength(0);

                        // Spec 0038: a client that floods the socket before the server's first read of the body makes Kestrel's own ceiling (eight times
                        // the limit) answer 413 before the counting stream has read a byte, and the count the test looks for is never recorded. The
                        // first 64 KiB is under the ceiling and over the limit: wait for the answer to it (or a few seconds), then go on with the rest. Only a
                        // body of 64 KiB or more reaches this point.
                        if (letTheServerReadFirst && sent <= 65536 + chunkSize)
                        {
                            var until = DateTime.UtcNow.AddSeconds(5);
                            while (Volatile.Read(ref answered) == 0 && DateTime.UtcNow < until)
                            {
                                await Task.Delay(5, timeout.Token);
                            }
                        }
                    }
                }

                if (framing == Framing.Chunked)
                {
                    output.Write(Encoding.ASCII.GetBytes("0" + Crlf + Crlf));
                }

                await stream.WriteAsync(output.ToArray(), timeout.Token);
            }
            catch (IOException)
            {
                // The server answered and closed (a 413 before the whole body was sent): the response decides, see below.
            }
            catch (SocketException)
            {
            }
            catch (ObjectDisposedException)
            {
            }
        });

        var text = new StringBuilder();
        var buffer = new byte[4096];
        try
        {
            int read;
            while ((read = await stream.ReadAsync(buffer, timeout.Token)) > 0)
            {
                Volatile.Write(ref answered, 1);
                text.Append(Encoding.UTF8.GetString(buffer, 0, read));
            }
        }
        catch (IOException)
        {
            // The connection was reset after the response (the client was still writing): what arrived before counts.
        }

        await writer;
        var response = text.ToString();
        Assert.StartsWith("HTTP/1.1 ", response);
        return new RawResponse(int.Parse(response.Substring(9, 3)), response);
    }

    private static string NewProbe() => Guid.NewGuid().ToString("N");

    /// <summary>The count the application's stream recorded for a request; when there is none, the failure says what the server saw instead of a bare KeyNotFoundException.</summary>
    private static long CountedFor(KestrelHost host, string probe, RawResponse response)
    {
        Assert.True(
            host.Reads.TryGetValue(probe, out var counted),
            "The application's counting stream recorded nothing for this request (a 413 with no count was given by the server's own ceiling, before the first counted read). Response: " + response.Status
                + ". Server saw: " + (KestrelHost.Traces.TryGetValue(probe, out var trace) ? trace : "no trace (the request never reached the harness)")
                + ". Response head: " + response.Text[..Math.Min(300, response.Text.Length)]);
        return counted;
    }

    private static void AssertSizeRulePassed(RawResponse response)
    {
        // The anonymous sign-in endpoint reads the body, then refuses it for its own reasons (the antiforgery token, or a body that is not
        // a sign-in): anything but 413 means the size rule let the body through.
        Assert.False(response.IsRequestTooLarge, response.Text);
        Assert.Equal(400, response.Status);
    }

    // AC-1
    [Fact]
    public async Task The_Host_Listens_On_Loopback_On_An_Assigned_Port_And_Answers_A_Plain_Tcp_Request()
    {
        Assert.Equal("127.0.0.1", host.Address.Host);
        Assert.True(host.Address.Port > 0);

        var response = await SendAsync(host, "GET", "/api/csrf", Framing.Declared, 0);

        Assert.Equal(200, response.Status);
        Assert.Contains("Server: Kestrel", response.Text);
    }

    // AC-1
    [Fact]
    public async Task A_Host_Stops_Listening_When_It_Is_Disposed()
    {
        var (factory, _) = await KestrelHost.StartAsync(postgres, new ConcurrentDictionary<string, long>());
        var port = factory.ClientOptions.BaseAddress.Port;
        using (var before = new TcpClient())
        {
            await before.ConnectAsync(IPAddress.Loopback, port);
        }

        await factory.DisposeAsync();

        using var after = new TcpClient();
        await Assert.ThrowsAnyAsync<SocketException>(async () => await after.ConnectAsync(IPAddress.Loopback, port));
    }

    // The hand-written writer: the same body, however it is framed, arrives whole (a writer that framed wrongly would turn the other tests green by accident).
    [Theory]
    [InlineData(Framing.Declared, 4096)]
    [InlineData(Framing.Chunked, 4096)]
    [InlineData(Framing.Chunked, 1)]
    public async Task The_Raw_Writer_Delivers_A_Known_Body_Whole_Whatever_The_Framing(Framing framing, int chunkSize)
    {
        var response = await SendAsync(host, "GET", "/api/_test/raw", framing, 1000, chunkSize: chunkSize, signedIn: true);

        Assert.Equal(200, response.Status);
        Assert.Contains("raw 1000", response.Text);
    }

    // AC-2
    [Fact]
    public async Task A_Declared_Body_Of_One_Byte_Over_The_Limit_Is_Refused_And_The_Limit_Itself_Passes()
    {
        var over = await SendAsync(host, "POST", "/api/auth/login", Framing.Declared, Limit + 1, prefix: "{\"username\":\"");
        var exact = await SendAsync(host, "POST", "/api/auth/login", Framing.Declared, Limit, prefix: "{\"username\":\"");

        Assert.True(over.IsRequestTooLarge, over.Text);
        Assert.Contains("İstek çok büyük.", over.Text);
        AssertSizeRulePassed(exact);
    }

    // AC-3
    [Theory]
    [InlineData(4096)]
    [InlineData(1)]
    public async Task A_Chunked_Body_Of_One_Byte_Over_The_Limit_Is_Refused_And_The_Limit_Itself_Passes_Whatever_The_Chunk_Size(int chunkSize)
    {
        var over = await SendAsync(host, "POST", "/api/auth/login", Framing.Chunked, Limit + 1, prefix: "{\"username\":\"", chunkSize: chunkSize);
        var exact = await SendAsync(host, "POST", "/api/auth/login", Framing.Chunked, Limit, prefix: "{\"username\":\"", chunkSize: chunkSize);

        Assert.True(over.IsRequestTooLarge, over.Text);
        AssertSizeRulePassed(exact);
    }

    // AC-4
    [Fact]
    public async Task A_Five_Megabyte_Chunked_Body_Is_Refused_And_The_Server_Reads_Hardly_More_Than_The_Limit()
    {
        var probe = NewProbe();

        var response = await SendAsync(host, "POST", "/api/auth/login", Framing.Chunked, 5_000_000, prefix: "{\"username\":\"", probe: probe, letTheServerReadFirst: true);

        Assert.True(response.IsRequestTooLarge, response.Text);
        Assert.InRange(CountedFor(host, probe, response), Limit, Limit + 1);
    }

    // AC-5: the ceiling. A read that does not go through the counting stream is stopped by the server's own limit (eight times the limit plus 1 KiB).
    [Fact]
    public async Task A_Read_Past_The_Counting_Stream_Is_Stopped_By_The_Servers_Own_Ceiling()
    {
        var probe = NewProbe();

        var response = await SendAsync(host, "GET", "/api/_test/original", Framing.Chunked, 5_000_000, probe: probe, signedIn: true);

        Assert.True(response.IsRequestTooLarge, response.Text);
        Assert.True(host.Reads[probe + ":own"] <= Ceiling, "read " + host.Reads[probe + ":own"]);
    }

    // AC-5: the ceiling must sit above the limit, because the server counts the framing of a chunked body too (about six bytes per data byte for 1-byte chunks).
    [Fact]
    public async Task The_Ceiling_Leaves_Room_For_The_Framing_Of_A_Body_Of_One_Byte_Chunks_At_The_Limit()
    {
        var atLimit = await SendAsync(host, "GET", "/api/_test/raw", Framing.Chunked, Limit, chunkSize: 1, signedIn: true);
        var over = await SendAsync(host, "GET", "/api/_test/raw", Framing.Chunked, Limit + 1, chunkSize: 1, signedIn: true);

        Assert.Equal(200, atLimit.Status);
        Assert.True(over.IsRequestTooLarge, over.Text);
    }

    // Measured for spec 0018 (the spec assumed otherwise): the pipe reader sits on the body the middleware replaced, so it is counted as well.
    [Fact]
    public async Task A_Read_Through_The_Body_Pipe_Reader_Is_Counted_By_The_Limit_As_Well()
    {
        var probe = NewProbe();

        var response = await SendAsync(host, "GET", "/api/_test/reader", Framing.Chunked, Limit + 1, probe: probe, signedIn: true);

        Assert.True(response.IsRequestTooLarge, response.Text);
        Assert.InRange(CountedFor(host, probe, response), Limit, Limit + 1);
    }

    // AC-6: the catch around the counting stream, in the real pipeline.
    [Theory]
    [InlineData(Framing.Declared)]
    [InlineData(Framing.Chunked)]
    public async Task An_Endpoint_That_Reads_The_Raw_Body_Gets_A_413_Over_The_Limit_And_A_200_Under_It(Framing framing)
    {
        var over = await SendAsync(host, "GET", "/api/_test/raw", framing, Limit + 1, signedIn: true);
        var under = await SendAsync(host, "GET", "/api/_test/raw", framing, Limit, signedIn: true);

        Assert.True(over.IsRequestTooLarge, over.Text);
        Assert.Equal(200, under.Status);
    }

    // AC-6: the filter on the catch: an unrelated failure is not turned into a 413.
    [Fact]
    public async Task A_Failure_That_Has_Nothing_To_Do_With_The_Body_Stays_A_500()
    {
        var response = await SendAsync(host, "GET", "/api/_test/boom", Framing.Declared, 0, signedIn: true);

        Assert.Equal(500, response.Status);
        Assert.DoesNotContain("requestTooLarge", response.Text);
    }
}
