using System.Globalization;
using Twin.Application;
using Twin.Domain;
using Twin.Simulation;

namespace Twin.Application.Tests;

/// <summary>
/// Spec 0024 (backlog B-36): a bidirectional control character changes how the digits of an answer are drawn, so an answer with a digit
/// and such a character is refused even when every number equals a stored value. The scenario is built by hand (stored: 820,000,000,
/// -50,000,000, years 1, 3, 5); the provider is a scripted fake.
/// </summary>
public class AssistantBidiControlTests
{
    private const string NoData = "Bu soruyu yanıtlayacak veri yok.";
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
    private static readonly AssistantCitation Year3Difference = new(3, AssistantFigure.Difference, -50_000_000m);

    private sealed class ScriptedClient(string text) : IAssistantClient
    {
        public string Name => "scripted";

        public Task<AssistantReply> AskAsync(AssistantPrompt prompt, CancellationToken cancellationToken) =>
            Task.FromResult(new AssistantReply(text, [Year3Difference]));
    }

    private sealed class ScriptedComparisonClient(string text, params ComparisonCitation[] citations) : IComparisonAssistantClient
    {
        public string Name => "scripted";

        public Task<ComparisonReply> AskAsync(ComparisonPrompt prompt, CancellationToken cancellationToken) =>
            Task.FromResult(new ComparisonReply(text, citations));
    }

    private static async Task<AssistantAnswer> AskAsync(string text)
    {
        var repo = new InMemoryScenarioRepository();
        var scenario = new Scenario(
            Guid.NewGuid(), "Gizli ad", Now.UtcDateTime, DataSource.Synthetic, 90_000_000m, 50_000, 200m, 0.20m,
            [
                new ScenarioPoint(1, 110_000_000m, 110_000_000m, 0m),
                new ScenarioPoint(3, 820_000_000m, 770_000_000m, -50_000_000m),
                new ScenarioPoint(5, 1_200_000_000m, 1_275_000_000m, 75_000_000m),
            ]);
        Assert.True(await repo.TryAddAsync(scenario, CancellationToken.None));
        var useCase = new AskAssistantUseCase(repo, new ScriptedClient(text), new AssistantOptions(TimeSpan.FromSeconds(5)));
        var result = await useCase.ExecuteAsync(new AskAssistantRequest(scenario.Id, "Üçüncü yıl fark ne?"), CancellationToken.None);
        Assert.True(result.IsSuccess);
        return result.Value!;
    }

    private static async Task AssertAccepted(string text)
    {
        var answer = await AskAsync(text);
        Assert.True(answer.HasData, $"'{Show(text)}' should be accepted");
    }

    private static async Task AssertRefused(string text)
    {
        var answer = await AskAsync(text);
        Assert.False(answer.HasData, $"'{Show(text)}' should be refused");
        Assert.Equal(NoData, answer.Text);
        Assert.Empty(answer.References);
    }

    private static string Show(string text) => string.Concat(text.Select(c => c < 0x20 || c > 0x7E ? $"<U+{(int)c:X4}>" : c.ToString()));

    private static async Task<bool> ComparisonHasDataAsync(string textFormat)
    {
        var repo = new InMemoryScenarioRepository();
        var save = new SaveScenarioUseCase(repo, new FixedTimeProvider(Now));
        var ids = new List<Guid>();
        foreach (var rate in new[] { "0.20", "0.15" })
        {
            var saved = await save.ExecuteAsync(new SaveScenarioRequest($"Gizli ad {rate}", new SimulationRequest("100000000", "50000", "200", rate)), CancellationToken.None);
            ids.Add(saved.Value!.Id);
        }

        var stored = (await new CompareScenariosUseCase(repo).ExecuteAsync(ids, null, CancellationToken.None)).Value!.Scenarios;
        var fund = stored[0].Scenario.Points.Single(p => p.Years == 5).ScenarioFundSizeTry;
        var text = string.Format(CultureInfo.InvariantCulture, textFormat, fund.ToString("N2", CultureInfo.InvariantCulture));
        var citation = new ComparisonCitation("Senaryo A", 5, AssistantFigure.Scenario, fund);
        var useCase = new AskComparisonAssistantUseCase(new CompareScenariosUseCase(repo), new ScriptedComparisonClient(text, citation), new AssistantOptions(TimeSpan.FromSeconds(5)));
        var result = await useCase.ExecuteAsync(new AskComparisonRequest(ids, "Hangi senaryo 5. yılda daha yüksek?"), CancellationToken.None);
        Assert.True(result.IsSuccess);
        if (!result.Value!.HasData)
        {
            Assert.Equal(NoData, result.Value.Text);
            Assert.Empty(result.Value.References);
        }

        return result.Value.HasData;
    }

    // Positive control: the plain text is accepted, so a refusal below comes from the bidi character alone.
    [Fact]
    public async Task PlainAnswer_IsAccepted() => await AssertAccepted("Yıl 3: 820.000.000 TRY.");

    // CB-1
    [Theory]
    [InlineData(0x061C)]
    [InlineData(0x200E)]
    [InlineData(0x200F)]
    [InlineData(0x202A)]
    [InlineData(0x202B)]
    [InlineData(0x202C)]
    [InlineData(0x202D)]
    [InlineData(0x202E)]
    [InlineData(0x2066)]
    [InlineData(0x2067)]
    [InlineData(0x2068)]
    [InlineData(0x2069)]
    public async Task EveryBidiControl_WithDigits_IsRefused(int codePoint) =>
        await AssertRefused($"Yıl 3: {(char)codePoint}820.000.000 TRY.");

    // CB-2
    [Theory]
    [InlineData("‮Yıl 3: 820.000.000 TRY.")]
    [InlineData("Yıl 3: 820.000.000 TRY.‮")]
    [InlineData("Yıl 3: 820.‮000.000 TRY.")]
    [InlineData("⁧Yıl⁩ 3: 820.000.000 TRY.")]
    [InlineData("Fon büyüklüğü ‮ çok uzakta; Yıl 3: 820.000.000 TRY.")]
    [InlineData("Yıl 3:‏ 820.000.000 TRY.")]
    public async Task BidiControl_AnywhereInTheText_IsRefused(string text) => await AssertRefused(text);

    [Theory]
    [InlineData("Yıl 5: {0} TRY.", true)]
    [InlineData("‮Yıl 5: {0} TRY.", false)]
    [InlineData("Yıl 5: {0}⁦ TRY.", false)]
    public async Task Comparison_Applies_The_Same_Rule(string format, bool accepted) =>
        Assert.Equal(accepted, await ComparisonHasDataAsync(format));

    // PB-1: no digit, nothing for the number check to protect.
    [Theory]
    [InlineData("Veri bulunamadı ‮")]
    [InlineData("‏ Bu soruya cevap yok ⁩")]
    public async Task BidiControl_WithoutDigits_IsNotRefusedByTheNumberCheck(string text)
    {
        var answer = await AskAsync(text);
        Assert.True(answer.HasData, $"'{Show(text)}' has no number and should be accepted");
    }

    // PB-2: the other format characters are still ignored.
    [Theory]
    [InlineData("Yıl 3: 82​0.000.000 TRY.")]
    [InlineData("Yıl 3: 820‍.000.000 TRY.")]
    [InlineData("Yıl 3: 820.000.000⁠ TRY.")]
    public async Task OtherFormatCharacters_AreStillIgnored(string text) => await AssertAccepted(text);
}
