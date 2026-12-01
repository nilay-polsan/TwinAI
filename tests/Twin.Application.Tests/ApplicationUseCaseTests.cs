using Twin.Application;
using Twin.Domain;
using Twin.Simulation;

namespace Twin.Application.Tests;

public class ApplicationUseCaseTests
{
    private static readonly SimulationRequest Reference = new("100000000", "50000", "200", "0.20");
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    private static (SaveScenarioUseCase Save, ScenarioQueries Queries, InMemoryScenarioRepository Repo) Create()
    {
        var repo = new InMemoryScenarioRepository();
        return (new SaveScenarioUseCase(repo, new FixedTimeProvider(Now)), new ScenarioQueries(repo), repo);
    }

    private static string[] Fields(IEnumerable<ValidationError> errors) => errors.Select(e => e.Field).Order().ToArray();

    // --- simulate -------------------------------------------------------------------------------------------

    [Fact]
    public void SimulateUseCase_Returns_Engine_Figures_Marked_As_Synthetic()
    {
        var result = new SimulateUseCase().Execute(Reference);

        Assert.True(result.IsSuccess);
        Assert.Equal(DataSource.Synthetic, result.Value!.Source);
        Assert.Equal(3, result.Value.Points.Count);
        Assert.Equal(820_000_000m, result.Value.Points[2].ScenarioFundSizeTry);
        Assert.Equal(120_000_000m, result.Value.Points[2].DifferenceTry);
    }

    [Fact]
    public void SimulateUseCase_Reports_Required_Fields()
    {
        var result = new SimulateUseCase().Execute(new SimulationRequest(null, "", "  ", null));

        Assert.False(result.IsSuccess);
        Assert.Equal(["duesIncreaseRate", "initialFund", "memberCount", "monthlyDues"], Fields(result.Errors));
        Assert.All(result.Errors, e => Assert.Equal(InputErrorCodes.Required, e.Code));
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("1,5")]
    [InlineData("1e5")]
    [InlineData("1.000.000")]
    public void SimulateUseCase_Rejects_Text_That_Is_Not_A_Number(string text)
    {
        var result = new SimulateUseCase().Execute(Reference with { MonthlyDuesTry = text });

        Assert.Contains(result.Errors, e => e.Field == "monthlyDues" && e.Code == InputErrorCodes.NotANumber);
    }

    [Fact]
    public void SimulateUseCase_Rejects_A_Fractional_Member_Count()
    {
        var result = new SimulateUseCase().Execute(Reference with { MemberCount = "1.5" });

        Assert.Contains(result.Errors, e => e.Field == "memberCount" && e.Code == InputErrorCodes.NotAnInteger);
    }

    [Fact]
    public void SimulateUseCase_Passes_Engine_Range_Errors_Through_Without_Correcting_Them()
    {
        var result = new SimulateUseCase().Execute(Reference with { MemberCount = "99999999999", DuesIncreaseRate = "2.01" });

        Assert.Contains(result.Errors, e => e.Field == "memberCount" && e.Code == ValidationCodes.OutOfRange);
        Assert.Contains(result.Errors, e => e.Field == "duesIncreaseRate" && e.Code == ValidationCodes.OutOfRange);
    }

    // --- save / list / open ---------------------------------------------------------------------------------

    [Fact]
    public async Task SaveScenarioUseCase_Persists_Immutable_Snapshot()
    {
        var (save, queries, repo) = Create();

        var saved = await save.ExecuteAsync(new SaveScenarioRequest("Referans", Reference), CancellationToken.None);

        Assert.True(saved.IsSuccess);
        Assert.Equal(1, repo.Count);
        var opened = await queries.OpenAsync(saved.Value!.Id, CancellationToken.None);
        Assert.True(opened.IsSuccess);
        Assert.Equal("Referans", opened.Value!.Name);
        Assert.Equal(Now.UtcDateTime, opened.Value.CreatedUtc);
        Assert.Equal(DateTimeKind.Utc, opened.Value.CreatedUtc.Kind);
        Assert.Equal(DataSource.Synthetic, opened.Value.Source);
        Assert.Equal((100_000_000m, 50_000, 200m, 0.20m),
            (opened.Value.InitialFundTry, opened.Value.MemberCount, opened.Value.MonthlyDuesTry, opened.Value.DuesIncreaseRate));
        Assert.Equal(244_000_000m, opened.Value.Points[0].ScenarioFundSizeTry);
        Assert.Equal(820_000_000m, opened.Value.Points[2].ScenarioFundSizeTry);
    }

    [Fact]
    public async Task SaveScenarioUseCase_Truncates_The_Creation_Time_To_Microseconds_So_It_Survives_Storage_Unchanged()
    {
        var repo = new InMemoryScenarioRepository();
        var withTicks = new DateTimeOffset(Now.Ticks + 7, TimeSpan.Zero); // 700 ns past a whole microsecond
        var save = new SaveScenarioUseCase(repo, new FixedTimeProvider(withTicks));

        var saved = await save.ExecuteAsync(new SaveScenarioRequest("Zaman", Reference), CancellationToken.None);

        Assert.Equal(Now.UtcDateTime, saved.Value!.CreatedUtc);
    }

    [Fact]
    public async Task SaveScenarioUseCase_Rejects_A_Taken_Name_And_Leaves_The_Existing_Record_Unchanged()
    {
        var (save, queries, repo) = Create();
        var first = await save.ExecuteAsync(new SaveScenarioRequest("Referans", Reference), CancellationToken.None);

        var second = await save.ExecuteAsync(new SaveScenarioRequest("Referans", Reference with { MemberCount = "1" }), CancellationToken.None);

        Assert.False(second.IsSuccess);
        Assert.Contains(second.Errors, e => e.Field == "name" && e.Code == InputErrorCodes.NameTaken);
        Assert.Equal(1, repo.Count);
        var stored = await queries.OpenAsync(first.Value!.Id, CancellationToken.None);
        Assert.Equal(50_000, stored.Value!.MemberCount);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task SaveScenarioUseCase_Rejects_An_Empty_Name(string? name)
    {
        var (save, _, repo) = Create();

        var result = await save.ExecuteAsync(new SaveScenarioRequest(name, Reference), CancellationToken.None);

        Assert.Contains(result.Errors, e => e.Field == "name" && e.Code == InputErrorCodes.NameRequired);
        Assert.Equal(0, repo.Count);
    }

    [Fact]
    public async Task SaveScenarioUseCase_Rejects_A_Name_Over_100_Characters_And_Accepts_Exactly_100()
    {
        var (save, _, repo) = Create();

        var tooLong = await save.ExecuteAsync(new SaveScenarioRequest(new string('a', 101), Reference), CancellationToken.None);
        var exact = await save.ExecuteAsync(new SaveScenarioRequest(new string('a', 100), Reference), CancellationToken.None);

        Assert.Contains(tooLong.Errors, e => e.Code == InputErrorCodes.NameTooLong);
        Assert.True(exact.IsSuccess);
        Assert.Equal(1, repo.Count);
    }

    [Fact]
    public async Task SaveScenarioUseCase_Trims_The_Name_Before_Storing()
    {
        var (save, _, _) = Create();

        var result = await save.ExecuteAsync(new SaveScenarioRequest("  Referans  ", Reference), CancellationToken.None);

        Assert.Equal("Referans", result.Value!.Name);
    }

    [Fact]
    public async Task SaveScenarioUseCase_Stores_Nothing_When_The_Input_Is_Invalid()
    {
        var (save, _, repo) = Create();

        var result = await save.ExecuteAsync(new SaveScenarioRequest("Geçersiz", Reference with { DuesIncreaseRate = "5" }), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(0, repo.Count);
    }

    [Fact]
    public async Task SaveScenarioUseCase_Reports_Name_And_Input_Errors_Together()
    {
        var (save, _, _) = Create();

        var result = await save.ExecuteAsync(new SaveScenarioRequest("", Reference with { MemberCount = "-1" }), CancellationToken.None);

        Assert.Equal(["memberCount", "name"], Fields(result.Errors));
    }

    [Fact]
    public async Task ScenarioQueries_List_Returns_Saved_Scenarios_And_Open_Unknown_Id_Is_NotFound()
    {
        var (save, queries, _) = Create();
        await save.ExecuteAsync(new SaveScenarioRequest("A", Reference), CancellationToken.None);
        await save.ExecuteAsync(new SaveScenarioRequest("B", Reference), CancellationToken.None);

        var list = await queries.ListAsync(CancellationToken.None);
        var missing = await queries.OpenAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Equal(["A", "B"], list.Select(s => s.Name).Order().ToArray());
        Assert.Contains(missing.Errors, e => e.Code == InputErrorCodes.NotFound);
    }
}
