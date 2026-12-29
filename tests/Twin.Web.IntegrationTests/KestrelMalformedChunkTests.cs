using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Twin.Web.IntegrationTests;

/// <summary>
/// Spec 0020: a body whose chunked framing is broken is a client error (400, code requestBodyInvalid), never a 500 and never an exception
/// page, on a real Kestrel listener (loopback, an assigned port, Development like the other host tests). The bytes are written by hand because
/// an HTTP client cannot produce a broken framing. The host is started here, not taken from <see cref="KestrelHost"/>, so the test can read
/// the application's log.
/// </summary>
[Collection(PostgresCollection.Name)]
[Trait("Category", "Integration")]
public class KestrelMalformedChunkTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const int Limit = 16384;
    private const string Crlf = "\r\n";

    private TwinFactory? _factory;
    private Uri _address = new("http://127.0.0.1:1/");
    private string _cookie = "";

    private sealed record RawResponse(int Status, string Text)
    {
        public bool IsInvalid => Status == 400 && Text.Contains("requestBodyInvalid");

        public bool IsRequestTooLarge => Status == 413 && Text.Contains("requestTooLarge");
    }

    public async Task InitializeAsync()
    {
        var factory = new TwinFactory(
            await postgres.CreateDatabaseAsync(),
            configureServices: services => services.AddSingleton<IStartupFilter>(new RawEndpoint()),
            keepRequestLines: true);
        factory.UseKestrel(0);
        factory.StartServer();
        var login = await new ApiClient(factory.CreateClient()).LoginAsync();
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        _factory = factory;
        _address = factory.ClientOptions.BaseAddress;
        _cookie = string.Join("; ", login.Headers.GetValues("Set-Cookie").Select(c => c.Split(';')[0]));
    }

    public async Task DisposeAsync()
    {
        if (_factory is not null)
        {
            await _factory.DisposeAsync();
        }
    }

    /// <summary>Behind the whole pipeline (so behind the body limit middleware): an endpoint that reads the raw body, as spec 0018's does.</summary>
    private sealed class RawEndpoint : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            next(app);
            app.Map("/api/_test/raw", branch => branch.Run(async context =>
            {
                long total = 0;
                var buffer = new byte[8192];
                int read;
                while ((read = await context.Request.Body.ReadAsync(buffer)) > 0)
                {
                    total += read;
                }

                await context.Response.WriteAsync("raw " + total);
            }));
            app.Map("/api/_test/disk", branch => branch.Run(_ => throw new IOException("disk is full")));
        };
    }

    /// <summary>One chunked request over a plain TCP connection; <paramref name="afterHeaders"/> is written byte for byte, nothing is added to it.</summary>
    private async Task<RawResponse> SendAsync(string method, string path, string afterHeaders, bool signedIn, bool dropAfterWrite = false)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        using var tcp = new TcpClient { NoDelay = true };
        await tcp.ConnectAsync(IPAddress.Loopback, _address.Port, timeout.Token);
        var stream = tcp.GetStream();
        var head = new StringBuilder();
        head.Append(method).Append(' ').Append(path).Append(" HTTP/1.1").Append(Crlf);
        head.Append("Host: 127.0.0.1:").Append(_address.Port).Append(Crlf);
        head.Append("Content-Type: application/json").Append(Crlf);
        head.Append("Connection: close").Append(Crlf);
        head.Append("Transfer-Encoding: chunked").Append(Crlf);
        if (signedIn)
        {
            head.Append("Cookie: ").Append(_cookie).Append(Crlf);
        }

        head.Append(Crlf);
        try
        {
            await stream.WriteAsync(Encoding.Latin1.GetBytes(head + afterHeaders), timeout.Token);
        }
        catch (IOException)
        {
            // The server answered and closed before everything was written: the response decides, see below.
        }

        if (dropAfterWrite)
        {
            // A reset, not a clean close: what a client that disappears in the middle of a body looks like to the server.
            tcp.Client.LingerState = new LingerOption(true, 0);
            return new RawResponse(0, "");
        }

        var text = new StringBuilder();
        var buffer = new byte[4096];
        try
        {
            int read;
            while ((read = await stream.ReadAsync(buffer, timeout.Token)) > 0)
            {
                text.Append(Encoding.UTF8.GetString(buffer, 0, read));
            }
        }
        catch (IOException)
        {
            // Reset after the response: what arrived before counts.
        }

        var response = text.ToString();
        Assert.StartsWith("HTTP/1.1 ", response);
        return new RawResponse(int.Parse(response.Substring(9, 3)), response);
    }

    private static string ValidBody(int bytes) => bytes.ToString("x") + Crlf + new string('a', bytes) + Crlf + "0" + Crlf + Crlf;

    /// <summary>The refusal: a 400 with the stable code and a Turkish title, and nothing of the exception, the body or the path, in the response or in the log.</summary>
    private void AssertRefusedWithoutDetail(RawResponse response)
    {
        Assert.True(response.IsInvalid, response.Text);
        Assert.Contains("İstek gövdesi geçersiz.", response.Text);
        foreach (var leak in new[] { "BadHttpRequestException", "Bad chunk", "Overflow", "IOException", "\"exception\"", " at Microsoft", "/api/_test/raw", "System." })
        {
            Assert.DoesNotContain(leak, response.Text);
        }

        var logged = string.Join("\n", _factory!.Logs.Concat(_factory.LogExceptions));
        Assert.DoesNotContain("Bad chunk", logged);
        Assert.DoesNotContain("OverflowException", logged);
        Assert.DoesNotContain("BadHttpRequestException", logged);
    }

    // The hand-written bytes themselves: a valid body arrives whole (a writer that framed wrongly would turn the other tests green by accident).
    [Fact]
    public async Task The_Raw_Bytes_Of_A_Valid_Chunked_Body_Are_Read_Whole()
    {
        var response = await SendAsync("GET", "/api/_test/raw", "5" + Crlf + "hello" + Crlf + "0" + Crlf + Crlf, signedIn: true);

        Assert.Equal(200, response.Status);
        Assert.Contains("raw 5", response.Text);
    }

    // AC-1: B-23 as measured: a chunk size that does not fit 31 bits makes the server throw an IOException (an overflow inside), which was a 500.
    [Theory]
    [InlineData("FFFFFFFFFFFFFFFF")]
    [InlineData("80000000")]
    public async Task A_Chunk_Size_Beyond_Thirty_One_Bits_Is_A_400_On_An_Endpoint_That_Reads_The_Raw_Body(string size)
    {
        var response = await SendAsync("GET", "/api/_test/raw", size + Crlf + "x", signedIn: true);

        AssertRefusedWithoutDetail(response);
    }

    // AC-2: the other broken framings that make the server throw while the body is read: a chunk size that is not hexadecimal, bytes where the chunk's
    // line end belongs. (A body that stops in the middle of a chunk makes the server answer 408 after its own data-rate timeout: not a broken framing, see the plan.)
    [Theory]
    [InlineData("zz" + Crlf + "x" + Crlf + "0" + Crlf + Crlf)]
    [InlineData("3" + Crlf + "abcXY0" + Crlf + Crlf)]
    public async Task Other_Broken_Framings_Are_A_400_Without_The_Exception_Page(string afterHeaders)
    {
        var response = await SendAsync("GET", "/api/_test/raw", afterHeaders, signedIn: true);

        AssertRefusedWithoutDetail(response);
    }

    // AC-3: the size limit is the same as before, next to the new refusal.
    [Fact]
    public async Task The_Size_Limit_Still_Answers_413_And_The_Limit_Itself_Passes()
    {
        var over = await SendAsync("GET", "/api/_test/raw", ValidBody(Limit + 1), signedIn: true);
        var exact = await SendAsync("GET", "/api/_test/raw", ValidBody(Limit), signedIn: true);

        Assert.True(over.IsRequestTooLarge, over.Text);
        Assert.Equal(200, exact.Status);
        Assert.Contains("raw " + Limit, exact.Text);
    }

    // AC-4: an endpoint that binds JSON: the framework's own 400, not a 500 and not a 413 (as measured before the change, so unchanged).
    [Theory]
    [InlineData("FFFFFFFFFFFFFFFF" + Crlf + "x")]
    [InlineData("zz" + Crlf + "x" + Crlf + "0" + Crlf + Crlf)]
    public async Task A_Broken_Framing_On_An_Endpoint_That_Binds_Json_Stays_A_400(string afterHeaders)
    {
        var response = await SendAsync("POST", "/api/auth/login", afterHeaders, signedIn: false);

        Assert.Equal(400, response.Status);
        Assert.DoesNotContain("requestTooLarge", response.Text);
        Assert.DoesNotContain("requestBodyInvalid", response.Text);
        Assert.Contains("\"status\":400", response.Text);
    }

    // Spec 0070 (B-44): the same broken framings on an endpoint that binds JSON, in Development on a real Kestrel listener: the answer is the detail-free 400
    // of spec 0026 (the four problem fields, nothing of the exception, the request or the path), and the log keeps no broken-framing detail either.
    [Theory]
    [InlineData("FFFFFFFFFFFFFFFF" + Crlf + "x")]
    [InlineData("zz" + Crlf + "x" + Crlf + "0" + Crlf + Crlf)]
    public async Task A_Broken_Framing_On_An_Endpoint_That_Binds_Json_Is_A_Detail_Free_400(string afterHeaders)
    {
        var response = await SendAsync("POST", "/api/auth/login", afterHeaders, signedIn: false);

        Assert.Equal(400, response.Status);
        Assert.Contains("application/problem+json", response.Text);
        var start = response.Text.IndexOf('{');
        var end = response.Text.LastIndexOf('}');
        Assert.True(start >= 0 && end > start, response.Text);
        using var doc = JsonDocument.Parse(response.Text.Substring(start, end - start + 1));
        Assert.Equal(["status", "title", "traceId", "type"], doc.RootElement.EnumerateObject().Select(p => p.Name).Order().ToArray());
        Assert.Equal(400, doc.RootElement.GetProperty("status").GetInt32());
        foreach (var leak in new[] { "BadHttpRequestException", "IOException", "Bad chunk", "Overflow", "JsonException", "exception", "details", "headers", "X-CSRF-TOKEN", "twin.csrf", "Cookie", "/api/auth/login", "LoginRequest", "System.", " at Microsoft" })
        {
            Assert.DoesNotContain(leak, response.Text);
        }

        var logged = string.Join("\n", _factory!.Logs.Concat(_factory.LogExceptions));
        Assert.DoesNotContain("Bad chunk", logged);
        Assert.DoesNotContain("OverflowException", logged);
        Assert.DoesNotContain("BadHttpRequestException", logged);
    }

    // Review round 1 F-1 (R-3): a binding failure of the framework is not a broken framing. In Development the framework lets it travel through the
    // middleware as an exception: the body is complete and well framed, only its content is wrong, so the answer stays the framework's own and never
    // becomes the body refusal. (Measured on main: the framework's 400 in Development carries the exception page, that is not ours to change.)
    [Theory]
    [InlineData("5" + Crlf + "{bad}" + Crlf + "0" + Crlf + Crlf)]
    [InlineData("0" + Crlf + Crlf)]
    public async Task A_Binding_Failure_On_An_Endpoint_That_Binds_Json_Is_Not_The_Body_Refusal(string afterHeaders)
    {
        var response = await SendAsync("POST", "/api/auth/login", afterHeaders, signedIn: false);

        Assert.Equal(400, response.Status);
        Assert.DoesNotContain("requestBodyInvalid", response.Text);
        Assert.DoesNotContain("requestTooLarge", response.Text);
    }

    // The filter is narrow: an IOException that has nothing to do with the body stays a 500, and is not turned into the body refusal.
    [Fact]
    public async Task An_Unrelated_IOException_Stays_A_500()
    {
        var response = await SendAsync("GET", "/api/_test/disk", "0" + Crlf + Crlf, signedIn: true);

        Assert.Equal(500, response.Status);
        Assert.DoesNotContain("requestBodyInvalid", response.Text);
    }

    // AC-6: valid bodies are not touched, whatever the chunk size.
    [Theory]
    [InlineData(1)]
    [InlineData(4096)]
    public async Task A_Valid_Chunked_Body_Passes_Whatever_The_Chunk_Size(int chunkSize)
    {
        var body = new StringBuilder();
        for (var sent = 0; sent < 3000; sent += chunkSize)
        {
            var size = Math.Min(chunkSize, 3000 - sent);
            body.Append(size.ToString("x")).Append(Crlf).Append('a', size).Append(Crlf);
        }

        var response = await SendAsync("GET", "/api/_test/raw", body + "0" + Crlf + Crlf, signedIn: true);

        Assert.Equal(200, response.Status);
        Assert.Contains("raw 3000", response.Text);
    }

    // AC-6 (R-5): the client resets the connection in the middle of a chunk: nobody is left to answer, the server stays up and writes no 500.
    [Fact]
    public async Task A_Client_That_Drops_The_Connection_In_The_Middle_Of_A_Chunk_Gets_No_Error_Answer_And_The_Server_Stays_Up()
    {
        await SendAsync("GET", "/api/_test/raw", "10" + Crlf + "abc", signedIn: true, dropAfterWrite: true);
        // Spec 0078: wait for the dropped request to be logged as finished (499) instead of a fixed 1.5 s: on a loaded runner Kestrel closed it later and the line was not there yet.
        // The wait only waits FOR the line; when it never comes the asserts below fail with their own message, nothing is accepted for its absence.
        var deadline = DateTime.UtcNow.AddSeconds(15);
        while (DateTime.UtcNow < deadline && !_factory!.Logs.Any(IsDroppedRequestFinished))
        {
            await Task.Delay(100);
        }

        var next = await SendAsync("GET", "/api/_test/raw", ValidBody(10), signedIn: true);

        Assert.Equal(200, next.Status);
        Assert.DoesNotContain(_factory!.Logs, line => line.Contains("Request finished") && line.Contains(" - 500 "));

        // Nothing is written for the dropped request: it ends as an aborted request (499) without a body. A refusal written to the dead connection would show its problem+json type here.
        Assert.Contains(_factory.Logs, IsDroppedRequestFinished);
        Assert.DoesNotContain(_factory.Logs, line => line.Contains("Request finished") && line.Contains("/api/_test/raw") && line.Contains("problem+json"));
    }

    private static bool IsDroppedRequestFinished(string line) =>
        line.Contains("Request finished") && line.Contains("/api/_test/raw - 499 - - ");
}
