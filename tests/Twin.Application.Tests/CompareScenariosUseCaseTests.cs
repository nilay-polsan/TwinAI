using Twin.Application;
using Twin.Domain;
using Twin.Simulation;

namespace Twin.Application.Tests;

public class CompareScenariosUseCaseTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    private static (CompareScenariosUseCase Compare, InMemoryScenarioRepository Repo, List<Guid> Ids) Create(params string[] rates)
    {
        var repo = new InMemoryScenarioRepository();
        var save = new SaveScenarioUseCase(repo, new FixedTimeProvider(Now));
        var ids = new List<Guid>();
        for (var i = 0; i < rates.Length; i++)
        {
            var saved = save.ExecuteAsync(new SaveScenarioRequest($"S{i}", new SimulationRequest("100000000", "50000", "200", rates[i])), CancellationToken.None).GetAwaiter().GetResult();
            ids.Add(saved.Value!.Id);
        }

        return (new CompareScenariosUseCase(repo), repo, ids);
    }

    private static string[] Codes(Result<ComparisonResult> r) => r.Errors.Select(e => $"{e.Field}:{e.Code}").ToArray();

    [Fact]
    public async Task CompareScenariosUseCase_Returns_Saved_Values_Unchanged_And_In_Selection_Order()
    {
        var (compare, _, ids) = Create("0.20", "0.10", "0");

        var result = await compare.ExecuteAsync([ids[2], ids[0], ids[1]], null, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal([ids[2], ids[0], ids[1]], result.Value!.Scenarios.Select(s => s.Scenario.Id).ToArray());
        Assert.Equal(ids[2], result.Value.ReferenceId); // default: the first selected
        var a = result.Value.Scenarios[1].Scenario;
        Assert.Equal(DataSource.Synthetic, a.Source);
        Assert.Equal(820_000_000m, a.Points[2].ScenarioFundSizeTry);
        Assert.Equal(120_000_000m, a.Points[2].DifferenceTry);
        Assert.Equal(700_000_000m, result.Value.Scenarios[0].Scenario.Points[2].ScenarioFundSizeTry);
        Assert.Null(result.Value.Scenarios[0].DifferenceToReference);
        Assert.Equal(120_000_000m, result.Value.Scenarios[1].DifferenceToReference![2].DifferenceTry);
    }

    [Fact]
    public async Task CompareScenariosUseCase_Uses_The_Chosen_Reference()
    {
        var (compare, _, ids) = Create("0.20", "0.10", "0");

        var result = await compare.ExecuteAsync(ids, ids[1], CancellationToken.None);

        Assert.Equal(ids[1], result.Value!.ReferenceId);
        Assert.Null(result.Value.Scenarios[1].DifferenceToReference);
        Assert.Equal(60_000_000m, result.Value.Scenarios[0].DifferenceToReference![2].DifferenceTry);
        Assert.Equal(-60_000_000m, result.Value.Scenarios[2].DifferenceToReference![2].DifferenceTry);
    }

    [Fact]
    public async Task CompareScenariosUseCase_Rejects_Fewer_Than_Two()
    {
        var (compare, repo, ids) = Create("0.20", "0.10");

        var result = await compare.ExecuteAsync([ids[0]], null, CancellationToken.None);

        Assert.Equal(["ids:comparisonTooFew"], Codes(result));
        Assert.Equal(0, repo.GetManyCalls);
    }

    [Fact]
    public async Task CompareScenariosUseCase_Rejects_More_Than_Five()
    {
        var (compare, _, ids) = Create("0.01", "0.02", "0.03", "0.04", "0.05", "0.06");

        var result = await compare.ExecuteAsync(ids, null, CancellationToken.None);

        Assert.Equal(["ids:comparisonTooMany"], Codes(result));
    }

    [Fact]
    public async Task CompareScenariosUseCase_Accepts_Exactly_Five()
    {
        var (compare, _, ids) = Create("0.01", "0.02", "0.03", "0.04", "0.05");

        var result = await compare.ExecuteAsync(ids, null, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(5, result.Value!.Scenarios.Count);
    }

    [Fact]
    public async Task CompareScenariosUseCase_Rejects_Duplicates()
    {
        var (compare, _, ids) = Create("0.20", "0.10");

        var result = await compare.ExecuteAsync([ids[0], ids[1], ids[0]], null, CancellationToken.None);

        Assert.Equal(["ids:comparisonDuplicate"], Codes(result));
    }

    [Fact]
    public async Task CompareScenariosUseCase_Rejects_Unknown_Scenario()
    {
        var (compare, _, ids) = Create("0.20", "0.10");

        var result = await compare.ExecuteAsync([ids[0], Guid.NewGuid()], null, CancellationToken.None);

        Assert.Equal(["ids:notFound"], Codes(result));
        Assert.Null(result.Value);
    }

    [Fact]
    public async Task CompareScenariosUseCase_Rejects_Reference_Not_Selected()
    {
        var (compare, _, ids) = Create("0.20", "0.10", "0");

        var result = await compare.ExecuteAsync([ids[0], ids[1]], ids[2], CancellationToken.None);

        Assert.Equal(["reference:referenceNotSelected"], Codes(result));
    }

    [Fact]
    public async Task CompareScenariosUseCase_Writes_Nothing()
    {
        var (compare, repo, ids) = Create("0.20", "0.10", "0");
        var before = repo.Count;

        await compare.ExecuteAsync(ids, ids[2], CancellationToken.None);
        await compare.ExecuteAsync([ids[0]], null, CancellationToken.None);

        Assert.Equal(before, repo.Count);
        Assert.Equal(1, repo.GetManyCalls); // one query for the whole selection, none for the rejected one
    }
}
