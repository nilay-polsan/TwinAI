using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using Xunit.Sdk;

namespace Twin.Web.IntegrationTests;

/// <summary>The real application (all layers) against a real PostgreSQL database.</summary>
public sealed class TwinFactory(string connectionString, string? adminUser = "admin", string? adminPassword = TwinFactory.AdminPassword, string? webRoot = null, string environment = "Development", Action<IServiceCollection>? configureServices = null, IReadOnlyDictionary<string, string>? settings = null, bool keepRequestLines = false)
    : WebApplicationFactory<Program>
{
    public const string AdminPassword = "Seed-Password-12345";

    /// <summary>Every log line the application wrote: category, level and rendered message.</summary>
    public ConcurrentQueue<string> Logs { get; } = new();

    /// <summary>Every log entry that carried an exception: category, level and the exception's full text (spec 0014 review L-1).</summary>
    public ConcurrentQueue<string> LogExceptions { get; } = new();

    /// <summary>The exceptions logged by any host of this test run, newest last (spec 0043): what a 500 is explained with. Hosts of one collection run one after the other, so the tail belongs to the failing test.</summary>
    public static ConcurrentQueue<string> RecentLogExceptions { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(environment);
        builder.ConfigureLogging(logging => logging.AddProvider(new CaptureLoggerProvider(Logs, LogExceptions, RecentLogExceptions)));
        // Spec 0027: the application holds the framework's request lines (they carry the scenario id) at Warning. A test that reads them as
        // evidence (the 499 of an aborted request, spec 0020) asks for them back here; no other test does.
        if (keepRequestLines)
        {
            builder.ConfigureServices(services => services.PostConfigure<LoggerFilterOptions>(options =>
                options.Rules.Add(new LoggerFilterRule(null, "Microsoft.AspNetCore.Hosting.Diagnostics", LogLevel.Information, null))));
        }
        builder.UseSetting("ConnectionStrings:TwinDb", connectionString);
        builder.UseSetting("Database:MigrateOnStartup", "true");
        if (webRoot is not null)
        {
            builder.UseWebRoot(webRoot);
        }

        foreach (var (key, value) in settings ?? new Dictionary<string, string>())
        {
            builder.UseSetting(key, value);
        }

        if (configureServices is not null)
        {
            builder.ConfigureTestServices(configureServices);
        }

        if (adminUser is not null)
        {
            builder.UseSetting("TWIN_SEED_ADMIN_USERNAME", adminUser);
            builder.UseSetting("TWIN_SEED_ADMIN_PASSWORD", adminPassword);
        }
    }
}

/// <summary>A browser-like client: keeps cookies and sends the antiforgery header the way the SPA does.</summary>
public sealed class ApiClient(HttpClient http, Func<IReadOnlyList<string>>? serverExceptions = null)
{
    private readonly Func<IReadOnlyList<string>> _serverExceptions = serverExceptions ?? (() => TwinFactory.RecentLogExceptions.ToArray());

    public async Task<HttpResponseMessage> GetAsync(string url) => await SendAsync(new HttpRequestMessage(HttpMethod.Get, url));

    public async Task<HttpResponseMessage> PostAsync(string url, object? body, bool withCsrf = true)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(body ?? new { }) };
        if (withCsrf)
        {
            request.Headers.Add("X-CSRF-TOKEN", await CsrfTokenAsync());
        }

        return await SendAsync(request);
    }

    private async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request) =>
        await ServerError.ExplainAsync(request, await ServerError.TimedAsync(() => http.SendAsync(request)), _serverExceptions);

    public async Task<HttpResponseMessage> LoginAsync(string username = "admin", string password = TwinFactory.AdminPassword) =>
        await PostAsync("/api/auth/login", new { username, password });

    private async Task<string> CsrfTokenAsync()
    {
        using var doc = await Json(await GetAsync("/api/csrf"));
        return doc.RootElement.GetProperty("token").GetString()!;
    }

    public static async Task<JsonDocument> Json(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync());
}

internal sealed class CaptureLoggerProvider(ConcurrentQueue<string> sink, ConcurrentQueue<string> exceptions, ConcurrentQueue<string> recent) : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName) => new Capture(categoryName, sink, exceptions, recent);

    public void Dispose()
    {
    }

    private sealed class Capture(string category, ConcurrentQueue<string> sink, ConcurrentQueue<string> exceptions, ConcurrentQueue<string> recent) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            sink.Enqueue($"{category}|{logLevel}|{formatter(state, exception)}");
            if (exception is not null)
            {
                exceptions.Enqueue($"{category}|{logLevel}|{exception}");
                recent.Enqueue($"{category}|{logLevel}|{exception}");
                while (recent.Count > 20)
                {
                    recent.TryDequeue(out _);
                }
            }
        }
    }
}

/// <summary>
/// Spec 0043. An intermittent 500 in an integration test used to surface as "Expected: OK, Actual: InternalServerError" and nothing else. At a 500 the test
/// stops with what is needed to find the cause: the request, how long it took (a database timeout shows as about 15 s), the response body and the
/// exceptions the application logged. No test expects a 500, so any 500 is a failure either way; the answers of every other status pass through.
/// </summary>
internal static class ServerError
{
    private const int Shown = 1500;

    public static async Task<(HttpResponseMessage Response, long Milliseconds)> TimedAsync(Func<Task<HttpResponseMessage>> send)
    {
        var watch = Stopwatch.StartNew();
        var response = await send();
        return (response, watch.ElapsedMilliseconds);
    }

    public static async Task<HttpResponseMessage> ExplainAsync(HttpRequestMessage request, (HttpResponseMessage Response, long Milliseconds) answered, Func<IReadOnlyList<string>> serverExceptions)
    {
        if (answered.Response.StatusCode != System.Net.HttpStatusCode.InternalServerError)
        {
            return answered.Response;
        }

        var body = await answered.Response.Content.ReadAsStringAsync();
        var logged = serverExceptions();
        throw new XunitException(
            $"The server answered 500 to {request.Method} {request.RequestUri?.PathAndQuery} after {answered.Milliseconds} ms."
            + $"{Environment.NewLine}Response body: {Cut(body)}"
            + $"{Environment.NewLine}Exceptions the application logged ({logged.Count}): {(logged.Count == 0 ? "none" : Cut(string.Join(Environment.NewLine + "---" + Environment.NewLine, logged.TakeLast(3))))}");
    }

    private static string Cut(string text) => text.Length <= Shown ? text : text[..Shown] + "… (cut)";
}
