using Twin.Application;

namespace Twin.Application.Tests;

/// <summary>Spec 0025: a scenario name with an invisible format character or a line/paragraph separator is refused (never sanitized).</summary>
public class ScenarioNameInvisibleCharacterTests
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

    // CB-1: inside the name, and also at an end (trim does not remove a format character).
    [Theory]
    [InlineData("a\u00adb")]
    [InlineData("a\u200bb")]
    [InlineData("a\u200eb")]
    [InlineData("a\u200fb")]
    [InlineData("a\u202ab")]
    [InlineData("a\u202eb")]
    [InlineData("a\u2060b")]
    [InlineData("a\u2066b")]
    [InlineData("a\u2069b")]
    [InlineData("a\u061cb")]
    [InlineData("a\ufeffb")]
    [InlineData("a\u2028b")]
    [InlineData("a\u2029b")]
    [InlineData("\u200bAd")]
    [InlineData("Ad\u202e")]
    [InlineData("a\U000E0041b")]
    public async Task Invisible_Format_Characters_Are_Rejected(string name)
    {
        var (save, repo) = Create();

        var result = await save.ExecuteAsync(new SaveScenarioRequest(name, Reference), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal([InputErrorCodes.NameInvisibleCharacters], NameCodes(result));
        Assert.Equal(0, repo.Count);
    }

    // CB-3: required, then too long, then control characters, then invisible characters; one error.
    [Fact]
    public async Task One_Name_Error_In_A_Fixed_Order_With_The_New_Code()
    {
        var (save, _) = Create();

        var onlyInvisible = await save.ExecuteAsync(new SaveScenarioRequest("\u200b", Reference), CancellationToken.None);
        var tooLong = await save.ExecuteAsync(new SaveScenarioRequest(new string('a', 101) + "\u200b", Reference), CancellationToken.None);
        var controlWins = await save.ExecuteAsync(new SaveScenarioRequest("a\u200b\u0001b", Reference), CancellationToken.None);
        var withBadInput = await save.ExecuteAsync(new SaveScenarioRequest("a\u200eb", Reference with { MemberCount = "x" }), CancellationToken.None);

        Assert.Equal([InputErrorCodes.NameInvisibleCharacters], NameCodes(onlyInvisible));
        Assert.Equal([InputErrorCodes.NameTooLong], NameCodes(tooLong));
        Assert.Equal([InputErrorCodes.NameInvalidCharacters], NameCodes(controlWins));
        Assert.Equal([InputErrorCodes.NameInvisibleCharacters], NameCodes(withBadInput));
        Assert.Contains(withBadInput.Errors, e => e.Field == "memberCount");
    }

    // CB-4 and PB-2: joiners used by emoji sequences and Persian text, combining marks and variation selectors still save.
    [Theory]
    [InlineData("Aile 👨\u200d👩\u200d👧")]
    [InlineData("می\u200cخواهم")]
    [InlineData("Plan ❤\ufe0f")]
    [InlineData("Şükrü’nün Ağır Senaryosu")]
    [InlineData("e\u0301")]
    public async Task Joiner_Emoji_Combining_Marks_And_Ordinary_Names_Still_Save(string name)
    {
        var (save, repo) = Create();

        var result = await save.ExecuteAsync(new SaveScenarioRequest(name, Reference), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(name, result.Value!.Name);
        Assert.Equal(1, repo.Count);
    }
}
