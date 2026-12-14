using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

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

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(environment);
        builder.ConfigureLogging(logging => logging.AddProvider(new CaptureLoggerProvider(Logs, LogExceptions)));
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
public sealed class ApiClient(HttpClient http)
{
    public async Task<HttpResponseMessage> GetAsync(string url) => await http.GetAsync(url);

    public async Task<HttpResponseMessage> PostAsync(string url, object? body, bool withCsrf = true)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(body ?? new { }) };
        if (withCsrf)
        {
            request.Headers.Add("X-CSRF-TOKEN", await CsrfTokenAsync());
        }

        return await http.SendAsync(request);
    }

    public async Task<HttpResponseMessage> LoginAsync(string username = "admin", string password = TwinFactory.AdminPassword) =>
        await PostAsync("/api/auth/login", new { username, password });

    private async Task<string> CsrfTokenAsync()
    {
        using var doc = await Json(await http.GetAsync("/api/csrf"));
        return doc.RootElement.GetProperty("token").GetString()!;
    }

    public static async Task<JsonDocument> Json(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync());
}

internal sealed class CaptureLoggerProvider(ConcurrentQueue<string> sink, ConcurrentQueue<string> exceptions) : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName) => new Capture(categoryName, sink, exceptions);

    public void Dispose()
    {
    }

    private sealed class Capture(string category, ConcurrentQueue<string> sink, ConcurrentQueue<string> exceptions) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            sink.Enqueue($"{category}|{logLevel}|{formatter(state, exception)}");
            if (exception is not null)
            {
                exceptions.Enqueue($"{category}|{logLevel}|{exception}");
            }
        }
    }
}
