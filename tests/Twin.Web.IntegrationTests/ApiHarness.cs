using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Twin.Web.IntegrationTests;

/// <summary>The real application (all layers) against a real PostgreSQL database.</summary>
public sealed class TwinFactory(string connectionString, string? adminUser = "admin", string? adminPassword = TwinFactory.AdminPassword, string? webRoot = null)
    : WebApplicationFactory<Program>
{
    public const string AdminPassword = "Seed-Password-12345";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:TwinDb", connectionString);
        builder.UseSetting("Database:MigrateOnStartup", "true");
        if (webRoot is not null)
        {
            builder.UseWebRoot(webRoot);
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
