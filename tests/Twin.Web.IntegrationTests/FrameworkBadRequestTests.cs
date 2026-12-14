using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Twin.Web.IntegrationTests;

/// <summary>
/// Spec 0026 (B-27): the framework's own 400 for a body it cannot bind (bad JSON, an empty body) is the same detail-free answer in Development as in
/// Production: no exception type, stack, request headers (CSRF token, cookies), path or endpoint name. An unexpected server error keeps the Development
/// exception detail. The host is the in-memory test server; the middleware under test does not depend on the transport.
/// </summary>
[Collection(PostgresCollection.Name)]
[Trait("Category", "Integration")]
public class FrameworkBadRequestTests(PostgresFixture postgres)
{
    private static readonly string[] Leaks =
        ["BadHttpRequestException", "JsonException", "exception", "details", "headers", "X-CSRF-TOKEN", "twin.csrf", "Cookie", "/api/auth/login", "LoginAsync", "LoginRequest", "System.", " at "];

    public static TheoryData<string, string> Cases => new()
    {
        { "Development", "{bad" },
        { "Development", "" },
        { "Production", "{bad" },
        { "Production", "" },
    };

    /// <summary>Behind the whole pipeline: an endpoint whose failure is not the client's.</summary>
    private sealed class BoomEndpoint : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            next(app);
            app.Map("/api/_test/boom", branch => branch.Run(_ => throw new InvalidOperationException("boom-secret-detail")));
        };
    }

    private async Task<(HttpStatusCode Status, string ContentType, string Text)> LoginWithBodyAsync(string environment, string body)
    {
        await using var factory = new TwinFactory(await postgres.CreateDatabaseAsync(), environment: environment);

        // Production sets the antiforgery and session cookies Secure; the in-memory client talks https so they work.
        var http = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        using var csrf = await ApiClient.Json(await http.GetAsync("/api/csrf"));
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login") { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        request.Headers.Add("X-CSRF-TOKEN", csrf.RootElement.GetProperty("token").GetString());
        var response = await http.SendAsync(request);
        return (response.StatusCode, response.Content.Headers.ContentType?.MediaType ?? "", await response.Content.ReadAsStringAsync());
    }

    private static string[] FieldNames(string json)
    {
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.EnumerateObject().Select(p => p.Name).Order().ToArray();
    }

    // CB-1 (Development) and PB-1 (Production): a detail-free 400 with exactly these fields.
    [Theory]
    [MemberData(nameof(Cases))]
    public async Task A_Body_The_Framework_Cannot_Bind_Is_A_Detail_Free_400(string environment, string body)
    {
        var (status, contentType, text) = await LoginWithBodyAsync(environment, body);

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal("application/problem+json", contentType);
        Assert.Equal(["status", "title", "traceId", "type"], FieldNames(text));
        using var doc = JsonDocument.Parse(text);
        Assert.Equal("Bad Request", doc.RootElement.GetProperty("title").GetString());
        Assert.Equal(400, doc.RootElement.GetProperty("status").GetInt32());
        foreach (var leak in Leaks)
        {
            Assert.DoesNotContain(leak, text);
        }
    }

    // CB-2: the two environments answer the same way (the trace id aside).
    [Theory]
    [InlineData("{bad")]
    [InlineData("")]
    public async Task Development_And_Production_Answer_The_Same(string body)
    {
        var development = await LoginWithBodyAsync("Development", body);
        var production = await LoginWithBodyAsync("Production", body);

        Assert.Equal(production.Status, development.Status);
        Assert.Equal(production.ContentType, development.ContentType);
        Assert.Equal(FieldNames(production.Text), FieldNames(development.Text));
    }

    // PB-2: an unexpected server error is not the client's mistake: Development keeps its exception detail (the developer's tool), and it stays a 500.
    [Fact]
    public async Task An_Unexpected_Exception_Keeps_The_Development_Exception_Detail()
    {
        await using var factory = new TwinFactory(await postgres.CreateDatabaseAsync(), configureServices: services => services.AddTransient<IStartupFilter, BoomEndpoint>());
        var http = factory.CreateClient();
        using var csrf = await ApiClient.Json(await http.GetAsync("/api/csrf"));
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/_test/boom");
        request.Headers.Add("Accept", "application/json");
        await new ApiClient(http).LoginAsync();
        var response = await http.SendAsync(request);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Contains("boom-secret-detail", await response.Content.ReadAsStringAsync());
    }
}
