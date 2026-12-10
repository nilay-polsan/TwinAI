using Twin.Application;

namespace Twin.Application.Tests;

/// <summary>Spec 0019: a scenario name with a control character or an unpaired surrogate is refused (never sanitized), with one name error in a fixed order.</summary>
public class ScenarioNameControlCharacterTests
{
    private static readonly SimulationRequest Reference = new("100000000", "50000", "200", "0.20");
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    private static (SaveScenarioUseCase Save, InMemoryScenarioRepository Repo) Create()
    {
        var repo = new InMemoryScenarioRepository();
        return (new SaveScenarioUseCase(repo, new FixedTimeProvider(Now)), repo);
    }

    private static string[] NameCodes(Twin.Simulation.Result<ScenarioDetails> result) =>
        result.Errors.Where(e => e.Field == "name").Select(e => e.Code).ToArray();

    // AC-1: inside the trimmed name, any control character (NUL, C0, DEL, C1, a tab, a line break) is refused.
    [Theory]
    [InlineData("a\u0000b")]
    [InlineData("a\u0001b")]
    [InlineData("a\u001fb")]
    [InlineData("a\u007fb")]
    [InlineData("a\u0085b")]
    [InlineData("a\tb")]
    [InlineData("a\nb")]
    [InlineData("a\rb")]
    public async Task Control_Characters_Inside_The_Name_Are_Rejected(string name)
    {
        var (save, repo) = Create();

        var result = await save.ExecuteAsync(new SaveScenarioRequest(name, Reference), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal([InputErrorCodes.NameInvalidCharacters], NameCodes(result));
        Assert.Equal(0, repo.Count);
    }

    // An unpaired surrogate cannot be written in an attribute argument (the metadata turns it into U+FFFD), so it is built here.
    [Fact]
    public async Task An_Unpaired_Surrogate_Is_Rejected_But_A_Valid_Pair_Is_Not()
    {
        var (save, repo) = Create();
        char high = (char)0xD800, low = (char)0xDC00;

        foreach (var name in new[] { $"a{high}b", $"a{low}b", $"{high}", $"a{low}{high}b" })
        {
            var result = await save.ExecuteAsync(new SaveScenarioRequest(name, Reference), CancellationToken.None);
            Assert.Equal([InputErrorCodes.NameInvalidCharacters], NameCodes(result));
        }

        Assert.Equal(0, repo.Count);
        var pair = await save.ExecuteAsync(new SaveScenarioRequest($"a{high}{low}b", Reference), CancellationToken.None);
        Assert.True(pair.IsSuccess);
    }

    // AC-4: a leading or trailing whitespace or control-looking whitespace is trimmed away and the name saves.
    [Theory]
    [InlineData("  Ad  ")]
    [InlineData("Ad\n")]
    [InlineData("\u0085Ad")]
    [InlineData("\tAd\r\n")]
    public async Task Leading_And_Trailing_Whitespace_Is_Trimmed_And_The_Name_Saves(string name)
    {
        var (save, repo) = Create();

        var result = await save.ExecuteAsync(new SaveScenarioRequest(name, Reference), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("Ad", result.Value!.Name);
        Assert.Equal(1, repo.Count);
        var again = await save.ExecuteAsync(new SaveScenarioRequest(" Ad", Reference), CancellationToken.None);
        Assert.Equal([InputErrorCodes.NameTaken], NameCodes(again));
    }

    // AC-5: ordinary names, a valid surrogate pair and exactly 100 characters save; 101 and a taken name keep their codes.
    [Theory]
    [InlineData("Şükrü’nün Ağır Senaryosu")]
    [InlineData("Plan 🙂")]
    [InlineData("Yıl-1 (zam %20): a/b, c;d")]
    public async Task Ordinary_Names_Save_As_Before(string name)
    {
        var (save, repo) = Create();

        var result = await save.ExecuteAsync(new SaveScenarioRequest(name, Reference), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(name, result.Value!.Name);
        Assert.Equal(1, repo.Count);
    }

    [Fact]
    public async Task A_Hundred_Character_Name_Saves_And_A_Hundred_And_One_Keeps_Its_Code()
    {
        var (save, _) = Create();

        var exact = await save.ExecuteAsync(new SaveScenarioRequest(new string('a', 100), Reference), CancellationToken.None);
        var tooLong = await save.ExecuteAsync(new SaveScenarioRequest(new string('b', 101), Reference), CancellationToken.None);
        var taken = await save.ExecuteAsync(new SaveScenarioRequest(new string('a', 100), Reference), CancellationToken.None);

        Assert.True(exact.IsSuccess);
        Assert.Equal([InputErrorCodes.NameTooLong], NameCodes(tooLong));
        Assert.Equal([InputErrorCodes.NameTaken], NameCodes(taken));
    }

    // AC-6 (A-1): one name error, in a fixed order: required, then too long, then invalid characters.
    [Theory]
    [InlineData(null, "nameRequired")]
    [InlineData("", "nameRequired")]
    [InlineData("   ", "nameRequired")]
    [InlineData("\t\r\n\u0085", "nameRequired")]
    [InlineData("\u0001", "nameInvalidCharacters")]
    [InlineData("\u0000", "nameInvalidCharacters")]
    public async Task One_Name_Error_In_A_Fixed_Order(string? name, string code)
    {
        var (save, repo) = Create();

        var result = await save.ExecuteAsync(new SaveScenarioRequest(name!, Reference), CancellationToken.None);

        Assert.Equal([code], NameCodes(result));
        Assert.Equal(0, repo.Count);
    }

    [Fact]
    public async Task A_Name_Over_100_Characters_With_A_NUL_Gets_Only_The_Too_Long_Code_And_Name_And_Input_Errors_Come_Together()
    {
        var (save, _) = Create();

        var tooLongWithNul = await save.ExecuteAsync(new SaveScenarioRequest(new string('a', 101) + "\u0000", Reference), CancellationToken.None);
        var both = await save.ExecuteAsync(new SaveScenarioRequest("a\u0000b", Reference with { MemberCount = "x" }), CancellationToken.None);

        Assert.Equal([InputErrorCodes.NameTooLong], NameCodes(tooLongWithNul));
        Assert.Equal([InputErrorCodes.NameInvalidCharacters], NameCodes(both));
        Assert.Contains(both.Errors, e => e.Field == "memberCount");
    }
}
