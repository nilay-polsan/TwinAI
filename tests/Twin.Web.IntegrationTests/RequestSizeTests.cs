using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Twin.Application;

namespace Twin.Web.IntegrationTests;

/// <summary>
/// Spec 0012: one request body limit for the whole API, on the real application and a real PostgreSQL database. The limit is enforced
/// by the application's own middleware (the test server does not apply Kestrel's limits), so these tests can show it failing.
/// </summary>
[Collection(PostgresCollection.Name)]
[Trait("Category", "Integration")]
public class RequestSizeTests(PostgresFixture postgres)
{
    private const int Limit = 16384;
    private const string BytesReadKey = "Twin.RequestBodyBytesRead";

    private sealed class CountingClient : IAssistantClient
    {
        public string Name => "counting";

        public int Calls { get; private set; }

        public Task<AssistantReply> AskAsync(AssistantPrompt prompt, CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult(new AssistantReply("Cevap yok.", []));
        }
    }

    /// <summary>Reports how many body bytes the application read for each request (read from the request's own item).</summary>
    private sealed class BytesReadCapture(List<long> sink) : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use(async (context, pipeline) =>
            {
                await pipeline();
                if (context.Items.TryGetValue(BytesReadKey, out var read) && read is long bytes)
                {
                    sink.Add(bytes);
                }
            });
            next(app);
        };
    }

    /// <summary>A body of unknown length (sent chunked) that produces the given number of bytes.</summary>
    private sealed class StreamedContent : HttpContent
    {
        private readonly long _total;
        private readonly byte[] _prefix;
        private readonly byte[] _suffix;

        public StreamedContent(long total, string prefix = "", string suffix = "")
        {
            _total = total;
            _prefix = Encoding.UTF8.GetBytes(prefix);
            _suffix = Encoding.UTF8.GetBytes(suffix);
            Headers.ContentType = new MediaTypeHeaderValue("application/json");
        }

        protected override async Task SerializeToStreamAsync(Stream stream, TransportContext? context)
        {
            var chunk = new byte[4096];
            Array.Fill(chunk, (byte)'a');
            long produced = 0;
            if (_prefix.Length > 0)
            {
                await stream.WriteAsync(_prefix);
                produced = _prefix.Length;
            }

            while (produced < _total - _suffix.Length)
            {
                var n = (int)Math.Min(chunk.Length, _total - _suffix.Length - produced);
                await stream.WriteAsync(chunk.AsMemory(0, n));
                produced += n;
            }

            await stream.WriteAsync(_suffix);
        }

        protected override bool TryComputeLength(out long length)
        {
            length = 0;
            return false;
        }
    }

    private async Task<(TwinFactory Factory, HttpClient Http, ApiClient Client)> StartAsync(
        IAssistantClient? provider = null, bool signedIn = true, IReadOnlyDictionary<string, string>? settings = null, List<long>? bytesRead = null)
    {
        var factory = new TwinFactory(
            await postgres.CreateDatabaseAsync(),
            configureServices: services =>
            {
                if (provider is not null)
                {
                    services.AddSingleton(provider);
                }

                if (bytesRead is not null)
                {
                    services.AddSingleton<IStartupFilter>(new BytesReadCapture(bytesRead));
                }
            },
            settings: settings);
        var http = factory.CreateClient();
        var client = new ApiClient(http);
        if (signedIn)
        {
            Assert.Equal(HttpStatusCode.OK, (await client.LoginAsync()).StatusCode);
        }

        return (factory, http, client);
    }

    private static async Task<string> CsrfAsync(HttpClient http)
    {
        using var doc = await ApiClient.Json(await http.GetAsync("/api/csrf"));
        return doc.RootElement.GetProperty("token").GetString()!;
    }

    private static async Task<HttpResponseMessage> PostRawAsync(HttpClient http, string url, HttpContent content, bool chunked = false, bool csrf = true)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = content };
        if (chunked)
        {
            request.Headers.TransferEncodingChunked = true;
        }

        if (csrf)
        {
            request.Headers.Add("X-CSRF-TOKEN", await CsrfAsync(http));
        }

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        return await http.SendAsync(request, timeout.Token);
    }

    /// <summary>A valid assistant request of exactly the given size in bytes (the extra property is ignored by the endpoint).</summary>
    private static string AssistantBody(int totalBytes, string filler = "a")
    {
        const string head = "{\"question\":\"Soru\",\"pad\":\"";
        const string tail = "\"}";
        var count = totalBytes - head.Length - tail.Length;
        var pad = string.Concat(Enumerable.Repeat(filler, (count / filler.Length) + 1))[..count];
        return head + pad + tail;
    }

    private static StringContent Json(string body) => new(body, Encoding.UTF8, "application/json");

    private static async Task<Guid> SaveAsync(ApiClient client, string name)
    {
        var saved = await client.PostAsync("/api/scenarios", new
        {
            name,
            input = new { initialFundTry = "100000000", memberCount = "50000", monthlyDuesTry = "200", duesIncreaseRate = "0.20" },
        });
        Assert.Equal(HttpStatusCode.Created, saved.StatusCode);
        using var doc = await ApiClient.Json(saved);
        return doc.RootElement.GetProperty("id").GetGuid();
    }

    private static async Task AssertRequestTooLargeAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        using var problem = await ApiClient.Json(response);
        Assert.Equal("requestTooLarge", problem.RootElement.GetProperty("code").GetString());
    }

    // AC-1
    [Fact]
    public async Task Requests_Under_The_Limit_Keep_Working_Including_The_Worst_Escaped_Assistant_Question()
    {
        var (factory, _, client) = await StartAsync();
        await using var _ = factory;
        var first = await SaveAsync(client, "Birinci");
        var second = await SaveAsync(client, "İkinci");

        var simulate = await client.PostAsync("/api/simulate", new { initialFundTry = "100000000", memberCount = "50000", monthlyDuesTry = "200", duesIncreaseRate = "0.20" });
        var compare = await client.GetAsync($"/api/scenarios/compare?ids={first},{second}");
        // 500 characters that all need the six-byte escape (a control character): the largest honest question.
        var worstQuestion = new string((char)1, 500);
        var assistant = await client.PostAsync($"/api/scenarios/{first}/assistant", new { question = worstQuestion });

        Assert.Equal(HttpStatusCode.OK, simulate.StatusCode);
        Assert.Equal(HttpStatusCode.OK, compare.StatusCode);
        Assert.Equal(HttpStatusCode.OK, assistant.StatusCode);
    }

    // AC-2
    [Fact]
    public async Task A_Declared_Body_Over_The_Limit_Is_Refused_Before_It_Reaches_A_Use_Case()
    {
        var provider = new CountingClient();
        var bytesRead = new List<long>();
        var (factory, http, client) = await StartAsync(provider, bytesRead: bytesRead);
        await using var _ = factory;
        var id = await SaveAsync(client, "Mevcut");
        var before = await (await client.GetAsync("/api/scenarios")).Content.ReadAsStringAsync();
        bytesRead.Clear();

        var assistant = await PostRawAsync(http, $"/api/scenarios/{id}/assistant", Json(AssistantBody(Limit + 1)));
        var save = await PostRawAsync(http, "/api/scenarios", Json(AssistantBody(Limit + 1)));
        var after = await (await client.GetAsync("/api/scenarios")).Content.ReadAsStringAsync();

        await AssertRequestTooLargeAsync(assistant);
        await AssertRequestTooLargeAsync(save);
        Assert.Equal(before, after);
        Assert.Equal(0, provider.Calls);
        Assert.Empty(bytesRead); // a declared length over the limit is refused without a single byte of the body being read
    }

    // AC-3
    [Fact]
    public async Task A_Chunked_Body_Over_The_Limit_Is_Refused_And_Reading_Stops_At_The_Limit()
    {
        var bytesRead = new List<long>();
        var (factory, http, client) = await StartAsync(bytesRead: bytesRead);
        await using var _ = factory;
        var id = await SaveAsync(client, "Mevcut");
        bytesRead.Clear();

        const string prefix = "{\"question\":\"Soru\",\"pad\":\"";
        var response = await PostRawAsync(http, $"/api/scenarios/{id}/assistant", new StreamedContent(50_000_000, prefix), chunked: true);

        await AssertRequestTooLargeAsync(response);
        var read = Assert.Single(bytesRead);
        Assert.InRange(read, Limit, Limit + 1);
    }

    // VERIFY 5b: bytes of a chunked body that the counting stream reads must not reach the logs or the response.
    [Fact]
    public async Task A_Chunked_Body_Over_The_Limit_Leaves_Its_Content_Neither_In_The_Response_Nor_In_The_Logs()
    {
        var (factory, http, client) = await StartAsync();
        await using var _ = factory;
        var id = await SaveAsync(client, "Mevcut");
        const string marker = "ZQXMARKERCHUNKED";

        var response = await PostRawAsync(
            http, $"/api/scenarios/{id}/assistant", new StreamedContent(Limit * 3, "{\"question\":\"Soru\",\"pad\":\"" + marker), chunked: true);
        var text = await response.Content.ReadAsStringAsync();

        await AssertRequestTooLargeAsync(response);
        Assert.DoesNotContain(marker, text);
        Assert.DoesNotContain(factory.Logs, line => line.Contains(marker));
    }

    // VERIFY 7a: the limit is for /api only; an oversized body to another path is not refused with the size problem.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_Body_Over_The_Limit_On_A_Path_Outside_Api_Is_Not_Refused_As_Too_Large(bool chunked)
    {
        var (factory, http, _) = await StartAsync();
        await using var _ = factory;
        HttpContent content = chunked ? new StreamedContent(Limit * 4, "{\"pad\":\"") : Json(AssistantBody(Limit * 4));

        var response = await PostRawAsync(http, "/not-api", content, chunked);
        var text = await response.Content.ReadAsStringAsync();

        Assert.NotEqual(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        Assert.DoesNotContain("requestTooLarge", text);
    }

    // AC-4
    [Fact]
    public async Task A_Body_Of_Exactly_The_Limit_Is_Accepted_And_One_Byte_More_Is_Refused()
    {
        var (factory, http, client) = await StartAsync();
        await using var _ = factory;
        var id = await SaveAsync(client, "Mevcut");
        var url = $"/api/scenarios/{id}/assistant";

        var exact = await PostRawAsync(http, url, Json(AssistantBody(Limit)));
        var over = await PostRawAsync(http, url, Json(AssistantBody(Limit + 1)));
        var exactChunked = await PostRawAsync(http, url, new StreamedContent(Limit, "{\"question\":\"Soru\",\"pad\":\"", "\"}"), chunked: true);
        var overChunked = await PostRawAsync(http, url, new StreamedContent(Limit + 1, "{\"question\":\"Soru\",\"pad\":\"", "\"}"), chunked: true);

        Assert.Equal(HttpStatusCode.OK, exact.StatusCode);
        await AssertRequestTooLargeAsync(over);
        Assert.Equal(HttpStatusCode.OK, exactChunked.StatusCode);
        await AssertRequestTooLargeAsync(overChunked);
    }

    // AC-5
    [Fact]
    public async Task The_Refusal_Is_A_Turkish_Problem_Without_The_Body_The_Path_Or_Detail_And_Nothing_Is_Logged()
    {
        var (factory, http, _) = await StartAsync();
        await using var _ = factory;
        const string marker = "ZQXMARKERBODY";

        var response = await PostRawAsync(http, "/api/scenarios", Json(AssistantBody(Limit + 1000, marker)));
        var text = await response.Content.ReadAsStringAsync();

        await AssertRequestTooLargeAsync(response);
        using var problem = System.Text.Json.JsonDocument.Parse(text);
        Assert.Equal("İstek çok büyük.", problem.RootElement.GetProperty("title").GetString());
        Assert.Equal(413, problem.RootElement.GetProperty("status").GetInt32());
        Assert.DoesNotContain(marker, text);
        Assert.DoesNotContain("/api/scenarios", text);
        Assert.DoesNotContain("   at ", text);
        Assert.DoesNotContain("Exception", text);
        Assert.DoesNotContain(factory.Logs, line => line.Contains(marker));
    }

    // AC-6
    [Fact]
    public async Task The_Size_Rule_Runs_Before_Sign_In_And_Before_The_Csrf_Check()
    {
        var (factory, anonymous, _) = await StartAsync(signedIn: false);
        await using var _ = factory;

        var login = await PostRawAsync(anonymous, "/api/auth/login", Json(AssistantBody(Limit + 1)));
        var noSession = await PostRawAsync(anonymous, "/api/scenarios", Json(AssistantBody(Limit + 1)));
        var noCsrf = await PostRawAsync(anonymous, "/api/scenarios", Json(AssistantBody(Limit + 1)), csrf: false);
        var small = await PostRawAsync(anonymous, "/api/scenarios", Json("{}"));

        await AssertRequestTooLargeAsync(login);
        await AssertRequestTooLargeAsync(noSession);
        await AssertRequestTooLargeAsync(noCsrf);
        Assert.Equal(HttpStatusCode.Unauthorized, small.StatusCode);
    }

    [Fact]
    public async Task A_Signed_In_Request_Without_The_Csrf_Token_Over_The_Limit_Is_Refused_For_Its_Size()
    {
        var (factory, http, _) = await StartAsync();
        await using var _ = factory;

        var response = await PostRawAsync(http, "/api/scenarios", Json(AssistantBody(Limit + 1)), csrf: false);

        await AssertRequestTooLargeAsync(response);
    }

    // AC-6 as amended (A-1): the 413 before sign-in rule is for a DECLARED length. A chunked body has no declared length, so a protected
    // route refuses an anonymous caller (401) before any byte is read, and the body is never counted.
    [Fact]
    public async Task An_Anonymous_Chunked_Body_Over_The_Limit_Gets_401_On_A_Protected_Route_Without_Being_Read()
    {
        var bytesRead = new List<long>();
        var (factory, anonymous, _) = await StartAsync(signedIn: false, bytesRead: bytesRead);
        await using var _ = factory;

        var response = await PostRawAsync(anonymous, "/api/scenarios", new StreamedContent(Limit + 1), chunked: true);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.DoesNotContain(bytesRead, read => read > 0);
    }

    // The sign-in route is open to anyone and reads its body, so a chunked body over the limit is counted there and refused with 413.
    [Fact]
    public async Task An_Anonymous_Chunked_Sign_In_Body_Over_The_Limit_Is_Refused_With_413_And_Reading_Stops_At_The_Limit()
    {
        var bytesRead = new List<long>();
        var (factory, anonymous, _) = await StartAsync(signedIn: false, bytesRead: bytesRead);
        await using var _ = factory;

        var response = await PostRawAsync(anonymous, "/api/auth/login", new StreamedContent(Limit + 1, "{\"pad\":\""), chunked: true);

        await AssertRequestTooLargeAsync(response);
        Assert.Contains(bytesRead, read => read == Limit + 1);
        Assert.DoesNotContain(bytesRead, read => read > Limit + 1);
    }

    // Review round 1, L-1: a very large setting must not break every body read (the slice length once overflowed to zero).
    [Fact]
    public async Task A_Huge_Limit_Setting_Does_Not_Break_Normal_Requests()
    {
        var (factory, _, client) = await StartAsync(settings: new Dictionary<string, string> { ["Http:MaxRequestBodyBytes"] = long.MaxValue.ToString(System.Globalization.CultureInfo.InvariantCulture) });
        await using var _ = factory;

        var id = await SaveAsync(client, "Büyük sınırda kaydedilen");
        var ask = await client.PostAsync($"/api/scenarios/{id}/assistant", new { question = "Soru" });

        Assert.Equal(HttpStatusCode.OK, ask.StatusCode);
    }

    // AC-7
    [Fact]
    public async Task The_Limit_Follows_The_Setting()
    {
        var (factory, _, client) = await StartAsync(settings: new Dictionary<string, string> { ["Http:MaxRequestBodyBytes"] = "120" });
        await using var _ = factory;

        // The sign-in body in StartAsync was under 120 bytes; a normal save body is over it.
        var save = await client.PostAsync("/api/scenarios", new
        {
            name = "Normalde kabul edilen senaryo",
            input = new { initialFundTry = "100000000", memberCount = "50000", monthlyDuesTry = "200", duesIncreaseRate = "0.20" },
        });

        await AssertRequestTooLargeAsync(save);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("abc")]
    public async Task A_Limit_Of_Zero_Or_Less_Stops_The_Application_At_Startup(string value)
    {
        await using var factory = new TwinFactory(
            await postgres.CreateDatabaseAsync(), settings: new Dictionary<string, string> { ["Http:MaxRequestBodyBytes"] = value });

        var error = Assert.ThrowsAny<Exception>(() => factory.CreateClient());

        Assert.Contains("Http:MaxRequestBodyBytes", Flatten(error));
    }

    private static string Flatten(Exception? error)
    {
        var text = new StringBuilder();
        for (var e = error; e is not null; e = e.InnerException)
        {
            text.AppendLine(e.Message);
        }

        return text.ToString();
    }
}
