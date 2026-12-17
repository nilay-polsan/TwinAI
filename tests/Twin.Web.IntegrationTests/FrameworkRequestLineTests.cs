using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Twin.Web.IntegrationTests;

/// <summary>
/// Spec 0027 (B-33): the framework's request lines ("Request starting ... /api/scenarios/&lt;id&gt;/assistant") carry the request path and
/// with it the scenario id, so the <c>Microsoft.AspNetCore.Hosting.Diagnostics</c> category is held at Warning: its information lines
/// are dropped, its warnings and errors still go out.
/// </summary>
[Collection(PostgresCollection.Name)]
[Trait("Category", "Integration")]
public class FrameworkRequestLineTests(PostgresFixture postgres)
{
    private const string Category = "Microsoft.AspNetCore.Hosting.Diagnostics";
    private const string InfoProbe = "FrameworkInfoYoklama";
    private const string WarningProbe = "FrameworkUyariYoklama";

    [Fact]
    public async Task HostingDiagnostics_DropsInformation_KeepsWarning()
    {
        await using var factory = new TwinFactory(await postgres.CreateDatabaseAsync());
        factory.CreateClient();
        var logger = factory.Services.GetRequiredService<ILoggerFactory>().CreateLogger(Category);

        logger.LogInformation(InfoProbe);
        logger.LogWarning(WarningProbe);

        Assert.DoesNotContain(factory.Logs, line => line.Contains(InfoProbe, StringComparison.Ordinal));
        Assert.Contains(factory.Logs, line => line.Contains(WarningProbe, StringComparison.Ordinal));
    }

    [Fact]
    public async Task ScenarioRequest_LeavesNoRequestLineWithTheId()
    {
        await using var factory = new TwinFactory(await postgres.CreateDatabaseAsync());
        var client = new ApiClient(factory.CreateClient());
        Assert.Equal(System.Net.HttpStatusCode.OK, (await client.LoginAsync()).StatusCode);
        var saved = await client.PostAsync("/api/scenarios", new
        {
            name = "KimlikliIstekSatiri",
            input = new { initialFundTry = "100000000", memberCount = "50000", monthlyDuesTry = "200", duesIncreaseRate = "0.20" },
        });
        using var doc = await ApiClient.Json(saved);
        var id = doc.RootElement.GetProperty("id").GetGuid();

        Assert.Equal(System.Net.HttpStatusCode.OK, (await client.GetAsync($"/api/scenarios/{id}")).StatusCode);

        Assert.DoesNotContain(factory.Logs, line => line.Contains("Request starting", StringComparison.Ordinal));
        Assert.DoesNotContain(factory.Logs, line => line.Contains(id.ToString(), StringComparison.OrdinalIgnoreCase));
    }
}
