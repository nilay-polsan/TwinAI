using Twin.Application;
using Twin.Domain;
using Twin.Simulation;

namespace Twin.Application.Tests;

/// <summary>
/// BR-7 (spec 0007): a scenario's data source travels with it. No use case produces a <c>Real</c> scenario, so these tests
/// write one straight into the repository (same figures as a saved synthetic one, only the source differs).
/// </summary>
public class RealScenarioTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    private static async Task<(InMemoryScenarioRepository Repo, Guid SyntheticId, Guid RealId)> SeedAsync()
    {
        var repo = new InMemoryScenarioRepository();
        var save = new SaveScenarioUseCase(repo, new FixedTimeProvider(Now));
        var saved = await save.ExecuteAsync(new SaveScenarioRequest("Örnek", new SimulationRequest("100000000", "50000", "200", "0.20")), CancellationToken.None);
        var synthetic = (await repo.GetAsync(saved.Value!.Id, CancellationToken.None))!;
        var real = new Scenario(
            Guid.NewGuid(), "Gerçek", synthetic.CreatedUtc, DataSource.Real,
            synthetic.InitialFundTry, synthetic.MemberCount, synthetic.MonthlyDuesTry, synthetic.DuesIncreaseRate, synthetic.Points);
        Assert.True(await repo.TryAddAsync(real, CancellationToken.None));
        return (repo, synthetic.Id, real.Id);
    }

    [Fact]
    public async Task ScenarioQueries_Open_Keeps_The_Real_Source_And_The_Synthetic_One()
    {
        var (repo, syntheticId, realId) = await SeedAsync();
        var queries = new ScenarioQueries(repo);

        var real = await queries.OpenAsync(realId, CancellationToken.None);
        var synthetic = await queries.OpenAsync(syntheticId, CancellationToken.None);

        Assert.Equal(DataSource.Real, real.Value!.Source);
        Assert.Equal(DataSource.Synthetic, synthetic.Value!.Source);
    }

    [Fact]
    public async Task CompareScenariosUseCase_Keeps_Each_Scenarios_Own_Source_In_Selection_Order()
    {
        var (repo, syntheticId, realId) = await SeedAsync();
        var compare = new CompareScenariosUseCase(repo);

        var realFirst = await compare.ExecuteAsync([realId, syntheticId], null, CancellationToken.None);
        var syntheticFirst = await compare.ExecuteAsync([syntheticId, realId], null, CancellationToken.None);

        Assert.Equal([DataSource.Real, DataSource.Synthetic], realFirst.Value!.Scenarios.Select(s => s.Scenario.Source).ToArray());
        Assert.Equal([DataSource.Synthetic, DataSource.Real], syntheticFirst.Value!.Scenarios.Select(s => s.Scenario.Source).ToArray());
    }
}
