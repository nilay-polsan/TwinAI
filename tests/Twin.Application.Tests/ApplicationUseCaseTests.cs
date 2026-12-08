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

    // F2: a Turkish user types "1.000" for one thousand; trailing zeros must not hide the extra decimals (AC-7).
    [Theory]
    [InlineData("monthlyDues", "1.000")]
    [InlineData("initialFund", "1000.000")]
    [InlineData("duesIncreaseRate", "0.20000")]
    public void SimulateUseCase_Rejects_Typed_Decimals_Beyond_The_Allowed_Scale_Even_When_They_Are_Zeros(string field, string text)
    {
        var request = field switch
        {
            "monthlyDues" => Reference with { MonthlyDuesTry = text },
            "initialFund" => Reference with { InitialFundTry = text },
            _ => Reference with { DuesIncreaseRate = text },
        };

        var result = new SimulateUseCase().Execute(request);

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, e => e.Field == field && e.Code == ValidationCodes.TooManyDecimals);
    }

    [Theory]
    [InlineData("100.000")]
    [InlineData("100.0")]
    public void SimulateUseCase_Rejects_A_Member_Count_Typed_With_Decimals_Even_When_They_Are_Zeros(string text)
    {
        var result = new SimulateUseCase().Execute(Reference with { MemberCount = text });

        Assert.Contains(result.Errors, e => e.Field == "memberCount" && e.Code == InputErrorCodes.NotAnInteger);
    }

    [Fact]
    public void SimulateUseCase_Rejects_A_Value_Whose_Fraction_Digits_A_Decimal_Would_Round_Away_Silently()
    {
        var result = new SimulateUseCase().Execute(Reference with { InitialFundTry = "1234567890123456789012345678.12" });

        Assert.Contains(result.Errors, e => e.Field == "initialFund" && e.Code == InputErrorCodes.TooManyDigits);
    }

    [Fact]
    public void SimulateUseCase_Keeps_Accepting_Two_Decimal_Money_And_Four_Decimal_Rates()
    {
        var result = new SimulateUseCase().Execute(new SimulationRequest("1000.50", "10", "200.00", "0.2000"));

        Assert.True(result.IsSuccess);
    }

    // F3: a body without "input" must be a field-error answer, never an unhandled exception.
    [Fact]
    public async Task SaveScenarioUseCase_Reports_A_Missing_Input_As_Required_Field_Errors()
    {
        var (save, _, repo) = Create();

        var result = await save.ExecuteAsync(new SaveScenarioRequest("Girdisiz", null!), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(["duesIncreaseRate", "initialFund", "memberCount", "monthlyDues"], Fields(result.Errors));
        Assert.All(result.Errors, e => Assert.Equal(InputErrorCodes.Required, e.Code));
        Assert.Equal(0, repo.Count);
    }

    // F-V2: a typo in one field must not hide the range errors of the others; the user sees every problem at once.
    [Fact]
    public void SimulateUseCase_Reports_Parse_Errors_And_Range_Errors_Of_Other_Fields_Together()
    {
        var result = new SimulateUseCase().Execute(new SimulationRequest("abc", "-1", "1.000", "5"));

        Assert.Equal(["duesIncreaseRate", "initialFund", "memberCount", "monthlyDues"], Fields(result.Errors));
        Assert.Contains(result.Errors, e => e.Field == "initialFund" && e.Code == InputErrorCodes.NotANumber);
        Assert.Contains(result.Errors, e => e.Field == "memberCount" && e.Code == ValidationCodes.OutOfRange);
        Assert.Contains(result.Errors, e => e.Field == "monthlyDues" && e.Code == ValidationCodes.TooManyDecimals);
        Assert.Contains(result.Errors, e => e.Field == "duesIncreaseRate" && e.Code == ValidationCodes.OutOfRange);
        Assert.Equal(4, result.Errors.Count);
    }

    [Fact]
    public void SimulateUseCase_Does_Not_Invent_A_Range_Error_For_A_Field_That_Failed_To_Parse()
    {
        var result = new SimulateUseCase().Execute(Reference with { MonthlyDuesTry = "abc" });

        Assert.Equal([new ValidationError("monthlyDues", InputErrorCodes.NotANumber)], result.Errors.ToArray());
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

    // --- spec 0008 (B-15): the server does not accept a plus-signed number ----------------------------------------

    private static SimulationRequest With(string field, string value) => field switch
    {
        "initialFund" => Reference with { InitialFundTry = value },
        "memberCount" => Reference with { MemberCount = value },
        "monthlyDues" => Reference with { MonthlyDuesTry = value },
        _ => Reference with { DuesIncreaseRate = value },
    };

    [Theory]
    [InlineData("initialFund", "+100000000")]
    [InlineData("memberCount", "+50000")]
    [InlineData("monthlyDues", "+200")]
    [InlineData("duesIncreaseRate", "+0.20")]
    [InlineData("duesIncreaseRate", "+20")]
    public void SimulateUseCase_Rejects_A_Plus_Signed_Number_In_Every_Numeric_Field(string field, string text)
    {
        var result = new SimulateUseCase().Execute(With(field, text));

        Assert.Equal([new ValidationError(field, InputErrorCodes.NotANumber)], result.Errors.ToArray());
    }

    [Theory]
    [InlineData("initialFund", "+100000000")]
    [InlineData("memberCount", "+50000")]
    [InlineData("monthlyDues", "+200")]
    [InlineData("duesIncreaseRate", "+0.20")]
    public async Task SaveScenarioUseCase_Rejects_A_Plus_Signed_Number_And_Stores_Nothing(string field, string text)
    {
        var (save, _, repo) = Create();

        var result = await save.ExecuteAsync(new SaveScenarioRequest("Artı", With(field, text)), CancellationToken.None);

        Assert.Equal([new ValidationError(field, InputErrorCodes.NotANumber)], result.Errors.ToArray());
        Assert.Equal(0, repo.Count);
    }

    [Fact]
    public void SimulateUseCase_Reports_Every_Plus_Signed_Field_In_One_Answer()
    {
        var result = new SimulateUseCase().Execute(new SimulationRequest("+1", "+2", "+3", "+0.1"));

        Assert.Equal(["duesIncreaseRate", "initialFund", "memberCount", "monthlyDues"], Fields(result.Errors));
        Assert.All(result.Errors, e => Assert.Equal(InputErrorCodes.NotANumber, e.Code));
    }

    [Theory]
    [InlineData("+")]
    [InlineData("+-5")]
    [InlineData("-+5")]
    [InlineData(" +5")]
    [InlineData("+5 ")]
    [InlineData("+ 5")]
    public void SimulateUseCase_Rejects_A_Lone_Or_Doubled_Or_Padded_Plus(string text)
    {
        var result = new SimulateUseCase().Execute(Reference with { MonthlyDuesTry = text });

        Assert.Equal([new ValidationError("monthlyDues", InputErrorCodes.NotANumber)], result.Errors.ToArray());
    }

    [Fact]
    public void SimulateUseCase_Still_Answers_A_Minus_Sign_With_The_Range_Error()
    {
        var result = new SimulateUseCase().Execute(Reference with { MonthlyDuesTry = "-5" });

        Assert.Equal([new ValidationError("monthlyDues", ValidationCodes.OutOfRange)], result.Errors.ToArray());
    }

    [Theory]
    [InlineData("0")]
    [InlineData("200")]
    [InlineData("0.5")]
    [InlineData(" 200 ")]
    public void SimulateUseCase_Still_Accepts_Unsigned_Numbers(string text)
    {
        Assert.True(new SimulateUseCase().Execute(Reference with { MonthlyDuesTry = text }).IsSuccess);
    }

    [Fact]
    public void SimulateUseCase_Accepts_The_Reference_Request_The_Client_Sends()
    {
        Assert.True(new SimulateUseCase().Execute(Reference).IsSuccess);
    }
}
