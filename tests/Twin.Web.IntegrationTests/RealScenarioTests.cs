using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Twin.Application;
using Twin.Domain;

namespace Twin.Web.IntegrationTests;

/// <summary>
/// BR-7 (spec 0007): the data source survives storage and the API. No use case produces a <c>Real</c> scenario, so the
/// tests write one straight into the repository: same figures as a saved synthetic scenario, only the source differs.
/// </summary>
[Collection(PostgresCollection.Name)]
[Trait("Category", "Integration")]
public class RealScenarioTests(PostgresFixture postgres)
{
    private async Task<(TwinFactory Factory, ApiClient Client, Guid SyntheticId, Guid RealId)> StartWithBothAsync()
    {
        var factory = new TwinFactory(await postgres.CreateDatabaseAsync());
        var client = new ApiClient(factory.CreateClient());
        Assert.Equal(HttpStatusCode.OK, (await client.LoginAsync()).StatusCode);

        var saved = await client.PostAsync("/api/scenarios", new
        {
            name = "Örnek",
            input = new { initialFundTry = "100000000", memberCount = "50000", monthlyDuesTry = "200", duesIncreaseRate = "0.20" },
        });
        Assert.Equal(HttpStatusCode.Created, saved.StatusCode);
        using var doc = await ApiClient.Json(saved);
        var syntheticId = doc.RootElement.GetProperty("id").GetGuid();

        await using var scope = factory.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IScenarioRepository>();
        var synthetic = (await repository.GetAsync(syntheticId, CancellationToken.None))!;
        var real = new Scenario(
            Guid.NewGuid(), "Gerçek", synthetic.CreatedUtc, DataSource.Real,
            synthetic.InitialFundTry, synthetic.MemberCount, synthetic.MonthlyDuesTry, synthetic.DuesIncreaseRate, synthetic.Points);
        Assert.True(await repository.TryAddAsync(real, CancellationToken.None));
        return (factory, client, syntheticId, real.Id);
    }

    [Fact]
    public async Task Persistence_Real_And_Synthetic_Sources_Survive_A_Round_Trip_Through_The_Database()
    {
        var (factory, _, syntheticId, realId) = await StartWithBothAsync();
        await using var _ = factory;

        await using var scope = factory.Services.CreateAsyncScope(); // a fresh DbContext: nothing is read from a tracked copy
        var repository = scope.ServiceProvider.GetRequiredService<IScenarioRepository>();
        var one = await repository.GetAsync(realId, CancellationToken.None);
        var other = await repository.GetAsync(syntheticId, CancellationToken.None);
        var many = await repository.GetManyAsync([realId, syntheticId], CancellationToken.None);

        Assert.Equal(DataSource.Real, one!.Source);
        Assert.Equal(DataSource.Synthetic, other!.Source);
        Assert.Equal(DataSource.Real, many.Single(s => s.Id == realId).Source);
        Assert.Equal(DataSource.Synthetic, many.Single(s => s.Id == syntheticId).Source);
    }

    [Fact]
    public async Task Api_Opening_A_Real_Scenario_Is_Labelled_Real_And_A_Synthetic_One_Synthetic()
    {
        var (factory, client, syntheticId, realId) = await StartWithBothAsync();
        await using var _ = factory;

        using var real = await ApiClient.Json(await client.GetAsync($"/api/scenarios/{realId}"));
        using var synthetic = await ApiClient.Json(await client.GetAsync($"/api/scenarios/{syntheticId}"));

        Assert.Equal("Real", real.RootElement.GetProperty("source").GetString());
        Assert.Equal("Synthetic", synthetic.RootElement.GetProperty("source").GetString());
    }

    [Fact]
    public async Task Api_Comparison_Labels_Each_Scenario_With_Its_Own_Source()
    {
        var (factory, client, syntheticId, realId) = await StartWithBothAsync();
        await using var _ = factory;

        using var doc = await ApiClient.Json(await client.GetAsync($"/api/scenarios/compare?ids={realId},{syntheticId}"));

        var sources = doc.RootElement.GetProperty("scenarios").EnumerateArray()
            .Select(s => (Id: s.GetProperty("scenario").GetProperty("id").GetGuid(), Source: s.GetProperty("scenario").GetProperty("source").GetString()))
            .ToArray();
        Assert.Equal([(realId, "Real"), (syntheticId, "Synthetic")], sources);
    }
}
