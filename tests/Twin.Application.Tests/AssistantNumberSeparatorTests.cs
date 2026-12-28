using System.Globalization;
using Twin.Application;
using Twin.Domain;
using Twin.Simulation;

namespace Twin.Application.Tests;

/// <summary>
/// Spec 0022: the number check reads a year label ("Yıl 3: 820.000.000"), refuses every symbol that can stand for an operation, reads
/// the number as it looks (an invisible character, a combining mark) and does not glue a year label to the group after it. The
/// scenario is built by hand, so the stored values are known: the stored years are 1, 3 and 5; the fund sizes are 110,000,000 /
/// 820,000,000 / 770,000,000 / 1,200,000,000 / 1,275,000,000; the differences are 0, -50,000,000 and 75,000,000; the monthly dues
/// and the member count are parameters (200 and 50,000 unless a test needs another stored value). The provider is a scripted fake.
/// </summary>
public class AssistantNumberSeparatorTests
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

    private static async Task<(Result<AssistantAnswer> Result, string Text)> AskAsync(string text, decimal dues = 200m, int members = 50_000)
    {
        var repo = new InMemoryScenarioRepository();
        var scenario = new Scenario(
            Guid.NewGuid(), "Gizli ad", Now.UtcDateTime, DataSource.Synthetic, 90_000_000m, members, dues, 0.20m,
            [
                new ScenarioPoint(1, 110_000_000m, 110_000_000m, 0m),
                new ScenarioPoint(3, 820_000_000m, 770_000_000m, -50_000_000m),
                new ScenarioPoint(5, 1_200_000_000m, 1_275_000_000m, 75_000_000m),
            ]);
        Assert.True(await repo.TryAddAsync(scenario, CancellationToken.None));
        var useCase = new AskAssistantUseCase(repo, new ScriptedClient(text), new AssistantOptions(TimeSpan.FromSeconds(5)));
        var result = await useCase.ExecuteAsync(new AskAssistantRequest(scenario.Id, "Üçüncü yıl fark ne?"), CancellationToken.None);
        return (result, text);
    }

    private static async Task AssertAccepted(string text, decimal dues = 200m, int members = 50_000)
    {
        var (result, _) = await AskAsync(text, dues, members);
        Assert.True(result.IsSuccess);
        Assert.True(result.Value!.HasData, $"'{Show(text)}' should be accepted");
    }

    // The fixed no-data answer, with no number and no reference (AC-11).
    private static async Task AssertRefused(string text, decimal dues = 200m, int members = 50_000)
    {
        var (result, _) = await AskAsync(text, dues, members);
        Assert.True(result.IsSuccess);
        Assert.False(result.Value!.HasData, $"'{Show(text)}' should be refused");
        Assert.Equal(NoData, result.Value.Text);
        Assert.Empty(result.Value.References);
    }

    private static string Show(string text) => text.Replace("\t", "<TAB>").Replace("\n", "<LF>");

    // AC-1
    [Theory]
    [InlineData("Yıl 3: 820.000.000 TRY.")]
    [InlineData("yıl 3: 820.000.000 TRY.")]
    [InlineData("YIL 3: 820.000.000 TRY.")]
    [InlineData("3. yıl: 820.000.000 TRY.")]
    [InlineData("Yıl 5: 1.200.000.000 TRY, Yıl 3: 820.000.000 TRY.")]
    public async Task LabelColonAfterYear_IsAccepted(string text) => await AssertAccepted(text);

    // AC-2
    [Theory]
    [InlineData("Yıl 3 - 820.000.000 TRY.")]
    [InlineData("Yıl 3 \u2013 820.000.000 TRY.")]
    [InlineData("Yıl 3 \u2014 820.000.000 TRY.")]
    [InlineData("Yıl 3-820.000.000 TRY.")]
    public async Task LabelDashForms_AreAccepted(string text) => await AssertAccepted(text);

    // AC-3 (and the narrowing: a label counts only for a stored year number)
    [Theory]
    [InlineData("Yıl 3: 999.000.000 TRY.")]
    [InlineData("Yıl 3 - 999.000.000 TRY.")]
    [InlineData("Yıl 7: 820.000.000 TRY.")]
    [InlineData("Yıl 2 - 820.000.000 TRY.")]
    public async Task LabelDoesNotWaiveValueCheck(string text) => await AssertRefused(text);

    // AC-4
    [Theory]
    [InlineData("820.000.000 - 770.000.000 TRY.")]
    [InlineData("820.000.000: 3")]
    [InlineData("Yıl 3: 820.000.000 - 770.000.000 TRY.")]
    [InlineData("Fon 3: 820.000.000 - 770.000.000 TRY.")]
    [InlineData("Yıl 3 + 5 TRY.")]
    [InlineData("Yıl 200: 820.000.000 TRY.")]
    [InlineData("Yıl 50000 - 820.000.000 TRY.")]
    public async Task SeparatorOutsideLabel_IsStillAnOperation(string text) => await AssertRefused(text);

    // A table cell border is not an operator: a row of a markdown table keeps working (spec 0022, R-3).
    [Theory]
    [InlineData("| Yıl 3 | 820.000.000 |")]
    [InlineData("| Yıl 5 | 1.200.000.000 | Yıl 3 | 820.000.000 |")]
    public async Task TableCellBorder_IsNotAnOperator(string text) => await AssertAccepted(text);

    // AC-5
    [Theory]
    [InlineData('\u2044')]
    [InlineData('\uFF0B')]
    [InlineData('\uFF0F')]
    [InlineData('\uFF0A')]
    [InlineData('\u2215')]
    [InlineData('\u22C5')]
    [InlineData('\u2014')]
    [InlineData('\u2192')]
    [InlineData('\u2795')]
    [InlineData('\u2797')]
    [InlineData('\u2716')]
    [InlineData('\uFF1A')]
    public async Task EverySymbolOperator_IsRefused(char symbol)
    {
        await AssertRefused($"820.000.000 {symbol} 770.000.000 TRY.");
        await AssertRefused($"3 {symbol} 5 TRY.");
    }

    // AC-6: 34 is a stored value here, so "3<invisible operator>4" read as 34 would pass.
    [Theory]
    [InlineData('\u2061')]
    [InlineData('\u2062')]
    [InlineData('\u2063')]
    [InlineData('\u2064')]
    public async Task InvisibleMathOperators_AreRefused(char invisible)
    {
        await AssertAccepted("Üye sayısı 34.", members: 34);
        await AssertRefused($"Üye sayısı 3{invisible}4.", members: 34);
        await AssertRefused($"Üye sayısı 3 {invisible} 4.", members: 34);
    }

    [Theory]
    [InlineData('\u200B')]
    [InlineData('\u200D')]
    public async Task ZeroWidthMarks_AreStillIgnored(char invisible) =>
        await AssertAccepted($"Fon 820{invisible}.000.000 TRY.");

    // AC-7 and the astral invisibles of B-31: 0 and 1 are stored (a difference and a year), 1,000,000,000 is not.
    [Theory]
    [InlineData("Fon 1\u0302000000000 TRY.")]
    [InlineData("Fon 820\u0301.000.000 TRY.")]
    [InlineData("Fon 1\U000E0100000000000 TRY.")]
    [InlineData("Fon 1\u3164000000000 TRY.")]
    [InlineData("Fon 1\u2800000000000 TRY.")]
    [InlineData("Fon 1\u200D\u0302000000000 TRY.")]
    public async Task CombiningMarkAfterDigit_IsRefused(string text) => await AssertRefused(text);

    // A format character outside the basic plane (a tag character) is dropped like a zero-width space: the number is read as it looks.
    [Fact]
    public async Task AstralFormatCharacter_IsDroppedLikeAZeroWidthSpace()
    {
        await AssertAccepted("Fon 820\U000E0020.000.000 TRY.");
        await AssertRefused("Fon 1\U000E0020000000000 TRY.");
    }

    // AC-8
    [Theory]
    [InlineData("Fon 820\t000\t000 TRY.")]
    [InlineData("Fon 820 000 000 TRY.")]
    public async Task TabJoinsLikeSpace(string text) => await AssertAccepted(text);

    [Theory]
    [InlineData("Fon 820\n000\n000 TRY.")]
    [InlineData("Fon 820\r\n000\r\n000 TRY.")]
    public async Task LineBreakDoesNotJoin(string text) => await AssertRefused(text);

    // AC-9: with dues 200 the number 200 is stored; with dues 3200 the number 3200 is, and "Yıl 3 200" must not be read as 3200.
    [Fact]
    public async Task YearLabelDoesNotGlueNextGroup()
    {
        await AssertAccepted("Yıl 3 200 üye.");
        await AssertRefused("Yıl 3 200 üye.", dues: 3200m);
        await AssertRefused("Yıl 1 820 000 000 TRY.");
    }

    [Fact]
    public async Task UnlabelledGroupStillJoins()
    {
        await AssertAccepted("Aidat 3 200 TRY.", dues: 3200m);
        await AssertRefused("Aidat 3 200 TRY.", dues: 200m);
        await AssertAccepted("Aidat 3\t200 TRY.", dues: 3200m);
    }

    // Review round 1 F-1: a mark, a control character or a filler between digit groups (not right after a digit) changes what the number
    // looks like, so the text is refused. 0 and 1 are stored: "1.000" would read as 1 and 0 and pass.
    [Theory]
    [InlineData("Fon 1.\u0302000 TRY.")]
    [InlineData("Fon 1 \u0302000 TRY.")]
    [InlineData("Fon 1,\u0302000 TRY.")]
    [InlineData("Fon 1\u0001000 TRY.")]
    [InlineData("Fon 1\u000B000 TRY.")]
    [InlineData("Fon 1\u000C000 TRY.")]
    [InlineData("Fon 1\u0085000 TRY.")]
    [InlineData("Fon 1\u2028000 TRY.")]
    [InlineData("Fon 1\u2029000 TRY.")]
    [InlineData("Fon 1\uE000000 TRY.")]
    [InlineData("Fon 1\u0378000 TRY.")]
    [InlineData("Fon 1 \u3164000 TRY.")]
    [InlineData("Fon 1 \u2800 000 TRY.")]
    public async Task InvisibleCharacterBetweenDigitGroups_IsRefused(string text) => await AssertRefused(text);

    // The documented behaviour stays: a tab joins, a line break separates, a mark inside a word is not a number's business.
    [Fact]
    public async Task MarkInsideAWord_IsNotANumberProblem() =>
        await AssertAccepted("Gizli sen\u0302aryo Yıl 3: 820.000.000 TRY.");

    // F-2: look-alikes of an operator between two stored values (820.000.000 and 770.000.000 are stored) are operations too.
    [Theory]
    [InlineData('\u0445')]
    [InlineData('\u0425')]
    [InlineData('\uFF58')]
    [InlineData('\uFF38')]
    [InlineData('\\')]
    [InlineData('\uFF3C')]
    [InlineData('\uFE68')]
    [InlineData('\u02C6')]
    public async Task OperatorLookAlike_IsRefused(char symbol) =>
        await AssertRefused($"820.000.000 {symbol} 770.000.000 TRY.");

    // Review round 2 #1: more shapes of the same kind. Normalization (NFKC) folds the compatibility forms, and any remaining single
    // other-symbol or modifier-symbol between two stored values is an operation (fail closed). 820.000.000 and 770.000.000 are stored.
    [Theory]
    [InlineData("\u2571")]
    [InlineData("\u2572")]
    [InlineData("\u2573")]
    [InlineData("\u2731")]
    [InlineData("\u204E")]
    [InlineData("\u2051")]
    [InlineData("\uFE13")]
    [InlineData("\uA789")]
    [InlineData("\u02C4")]
    [InlineData("\u02E3")]
    [InlineData("\u2093")]
    [InlineData("\u24CD")]
    [InlineData("\U0001D431")]
    [InlineData("\U0001D7D0")]
    public async Task OperatorSymbolShapes_AreRefused(string symbol) =>
        await AssertRefused($"820.000.000 {symbol} 770.000.000 TRY.");

    // Review round 3, Low-1: a character that is an operator before the normalization but folds into something longer or into a
    // non-operator (::=, ==, repeated integrals, a/c, c/o) is still an operator.
    [Theory]
    [InlineData("\u2A74")]
    [InlineData("\u2A75")]
    [InlineData("\u2A76")]
    [InlineData("\u222C")]
    [InlineData("\u222D")]
    [InlineData("\u222F")]
    [InlineData("\u2230")]
    [InlineData("\u2A0C")]
    [InlineData("\u2100")]
    [InlineData("\u2105")]
    public async Task OperatorThatFoldsIntoSomethingLonger_IsRefused(string symbol) =>
        await AssertRefused($"820.000.000 {symbol} 770.000.000 TRY.");

    // Review round 3, Low-2: punctuation stars (named in the list), an emoji outside the basic plane (it is one rune but two UTF-16
    // units), a basic-plane emoji and symbols that read as emoji are operations: refused, fail closed.
    [Theory]
    [InlineData("\u2042")]
    [InlineData("\u066D")]
    [InlineData("\U0001F642")]
    [InlineData("\U0001F4B2")]
    [InlineData("\u2705")]
    [InlineData("\u263A")]
    [InlineData("\u2605")]
    [InlineData("\u2713")]
    [InlineData("\u00B0")]
    [InlineData("\u00A9")]
    [InlineData("\u00B1")]
    [InlineData("\u2248")]
    [InlineData("\u2265")]
    [InlineData("~")]
    [InlineData("\u25B2")]
    public async Task StarEmojiAndSymbolBetweenNumbers_AreRefused(string symbol) =>
        await AssertRefused($"820.000.000 {symbol} 770.000.000 TRY.");

    // Guards against over-tightening: plain punctuation, a currency sign, a per-mille sign, a bullet, an ellipsis, an ampersand and words
    // between two numbers are not operations.
    [Theory]
    [InlineData("820.000.000 % 770.000.000 TRY.")]
    [InlineData("820.000.000 \u20BA 770.000.000.")]
    [InlineData("820.000.000 \u2030 770.000.000 TRY.")]
    [InlineData("820.000.000 \u2022 770.000.000 TRY.")]
    [InlineData("820.000.000 \u2026 770.000.000 TRY.")]
    [InlineData("820.000.000 & 770.000.000 TRY.")]
    [InlineData("Yıl 5 ay 3 gün.")]
    [InlineData("820.000.000 ve 770.000.000 TRY.")]
    public async Task PlainPunctuationCurrencyAndWords_AreNotOperators(string text) => await AssertAccepted(text);

    // Guards: a table border (box drawing, broken bar) and a plain letter are not operators.
    [Theory]
    [InlineData("\u2502 Yıl 3 \u2502 820.000.000 \u2502")]
    [InlineData("\u00A6 Yıl 3 \u00A6 820.000.000 \u00A6")]
    [InlineData("Fon 3 a 5 TRY.")]
    public async Task BorderAndLetter_AreNotOperators(string text) => await AssertAccepted(text);

    // Spec 0072 (B-37): horizontal box-drawing lines (not table borders), a hyphen bullet, a katakana prolonged sound mark, a double
    // vertical line, a swung dash, an overline and the Greek/Latin chi look-alikes of x are operations between two stored values.
    [Theory]
    [InlineData("─")]
    [InlineData("━")]
    [InlineData("┄")]
    [InlineData("┅")]
    [InlineData("┈")]
    [InlineData("┉")]
    [InlineData("╌")]
    [InlineData("╍")]
    [InlineData("═")]
    [InlineData("╴")]
    [InlineData("╶")]
    [InlineData("╸")]
    [InlineData("╺")]
    [InlineData("╼")]
    [InlineData("╾")]
    [InlineData("⁃")]
    [InlineData("ー")]
    [InlineData("‖")]
    [InlineData("⁓")]
    [InlineData("‾")]
    [InlineData("χ")]
    [InlineData("Χ")]
    [InlineData("ꭓ")]
    public async Task HorizontalBoxDrawingAndLookAlikes_AreRefused(string symbol)
    {
        await AssertRefused($"820.000.000 {symbol} 770.000.000 TRY.");
        await AssertRefused($"3 {symbol} 5 TRY.");
    }

    // Spec 0072: the table cell border exception is the vertical (and corner/junction) pieces only.
    [Theory]
    [InlineData("| Yıl 3 | 820.000.000 |")]
    [InlineData("¦ Yıl 3 ¦ 820.000.000 ¦")]
    [InlineData("│ Yıl 3 │ 820.000.000 │")]
    [InlineData("┃ Yıl 3 ┃ 820.000.000 ┃")]
    [InlineData("║ Yıl 3 ║ 820.000.000 ║")]
    [InlineData("┊ Yıl 3 ┊ 820.000.000 ┊")]
    [InlineData("╎ Yıl 3 ╎ 820.000.000 ╎")]
    [InlineData("┼ Yıl 3 ┼ 820.000.000 ┼")]
    public async Task VerticalTableBorders_AreStillNotOperators(string text) => await AssertAccepted(text);

    // Review round 2 #2: a dot-grouped number right after the label is one chain like a space-grouped one.
    [Theory]
    [InlineData("Yıl 1 820.000.000 TRY.")]
    [InlineData("Yıl 3 200.000 üye.")]
    public async Task YearLabelWithDotGroupedNumber_IsNotUnGlued(string text) => await AssertRefused(text);

    // Review round 2 #5: "Yıl 3 200 000" with 200,000 stored is refused too (the chained-group rule of A-5 fails closed).
    [Fact]
    public async Task YearLabelWithChainedGroups_FailsClosedEvenWhenTheRemainderIsStored() =>
        await AssertRefused("Yıl 3 200 000 TRY.", dues: 200_000m);

    // Review round 2 #3: only a space character un-glues the label from the group after it (spec R-5): an apostrophe, an underscore and a
    // tab keep the number together (200 is stored, 3200 is not).
    [Theory]
    [InlineData("Yıl 3'200 üye.")]
    [InlineData("Yıl 3\u2019200 üye.")]
    [InlineData("Yıl 3_200 üye.")]
    [InlineData("Yıl 3\u0009200 üye.")]
    public async Task YearLabelIsUnGluedOnlyBySpaces_Refused(string text) => await AssertRefused(text);

    [Theory]
    [InlineData("Yıl 3 200 üye.")]
    [InlineData("Yıl 3\u00A0200 üye.")]
    [InlineData("Yıl 3\u2009200 üye.")]
    public async Task YearLabelIsUnGluedOnlyBySpaces_Accepted(string text) => await AssertAccepted(text);

    // F-3: zero groups and a following group are not un-glued from the label: "Yıl 1 000 000" is 1,000,000 to a reader, not year 1 and 0.
    [Theory]
    [InlineData("Yıl 1 000 000 TRY.")]
    [InlineData("Yıl 3 000 TRY.")]
    [InlineData("Yıl 5 000 000 000 TRY.")]
    [InlineData("Yıl 1 820 000 000 TRY.")]
    [InlineData("Yıl 1 200 000 TRY.")]
    public async Task YearLabel_IsNotUnGluedFromZeroOrChainedGroups(string text) => await AssertRefused(text);

    // F-5: the label is exactly the word "yıl" on its own, then spaces, then the stored year number, then the separator on the same line.
    [Theory]
    [InlineData("Yılı 3: 820.000.000 TRY.")]
    [InlineData("yılı 3: 820.000.000 TRY.")]
    [InlineData("Geçenyıl 3: 820.000.000 TRY.")]
    [InlineData("yıl3: 820.000.000 TRY.")]
    [InlineData("YİL 3: 820.000.000 TRY.")]
    [InlineData("Yil 3: 820.000.000 TRY.")]
    [InlineData("yıl 3\u000A: 820.000.000 TRY.")]
    [InlineData("Yıl 3\u000A- 820.000.000 TRY.")]
    [InlineData("Yıl 3\u000D\u000A- 820.000.000 TRY.")]
    [InlineData("Yıl 33: 820.000.000 TRY.")]
    [InlineData("Yıl 3.5: 820.000.000 TRY.")]
    public async Task LabelWordBoundary_IsExact(string text) => await AssertRefused(text);

    // F-4: the stored years are the label: every year the engine stores is a label (the label list cannot drift from the engine).
    [Fact]
    public async Task EveryStoredYear_IsAYearLabel()
    {
        var repo = new InMemoryScenarioRepository();
        var save = new SaveScenarioUseCase(repo, new FixedTimeProvider(Now));
        var saved = await save.ExecuteAsync(new SaveScenarioRequest("Gizli ad", new SimulationRequest("100000000", "50000", "200", "0.20")), CancellationToken.None);
        var scenario = (await repo.GetAsync(saved.Value!.Id, CancellationToken.None))!;
        Assert.NotEmpty(scenario.Points);
        foreach (var point in scenario.Points)
        {
            var citation = new AssistantCitation(point.Years, AssistantFigure.Scenario, point.ScenarioFundSizeTry);
            var useCase = new AskAssistantUseCase(repo, new CitingClient($"Yıl {point.Years}: {point.ScenarioFundSizeTry:0} TRY.", citation), new AssistantOptions(TimeSpan.FromSeconds(5)));
            var result = await useCase.ExecuteAsync(new AskAssistantRequest(scenario.Id, "Fon ne?"), CancellationToken.None);
            Assert.True(result.Value!.HasData, $"year {point.Years} should be a label");
        }
    }

    private sealed class CitingClient(string text, AssistantCitation citation) : IAssistantClient
    {
        public string Name => "scripted";

        public Task<AssistantReply> AskAsync(AssistantPrompt prompt, CancellationToken cancellationToken) =>
            Task.FromResult(new AssistantReply(text, [citation]));
    }

    // AC-11: the comparison assistant uses the same check, and a refusal is the fixed no-data answer.
    private static async Task<bool> ComparisonHasDataAsync(Func<IReadOnlyList<ComparedScenario>, (string Text, ComparisonCitation[] Citations)> reply)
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
        var (text, citations) = reply(stored);
        var useCase = new AskComparisonAssistantUseCase(new CompareScenariosUseCase(repo), new ScriptedComparisonClient(text, citations), new AssistantOptions(TimeSpan.FromSeconds(5)));
        var result = await useCase.ExecuteAsync(new AskComparisonRequest(ids, "Hangi senaryo 5. yılda daha yüksek?"), CancellationToken.None);
        Assert.True(result.IsSuccess);
        if (!result.Value!.HasData)
        {
            Assert.Equal(NoData, result.Value.Text);
            Assert.Empty(result.Value.References);
        }

        return result.Value.HasData;
    }

    private static string Money(decimal value) => value.ToString("N2", CultureInfo.InvariantCulture);

    [Fact]
    public async Task RejectedAnswerIsTheFixedNoData_And_Comparison_Applies_The_Same_Rules()
    {
        Assert.True(await ComparisonHasDataAsync(stored =>
        {
            var fund = stored[0].Scenario.Points.Single(p => p.Years == 5).ScenarioFundSizeTry;
            return ($"Yıl 5: {Money(fund)} TRY.", [new ComparisonCitation("Senaryo A", 5, AssistantFigure.Scenario, fund)]);
        }));
        Assert.False(await ComparisonHasDataAsync(stored =>
        {
            var fund = stored[0].Scenario.Points.Single(p => p.Years == 5).ScenarioFundSizeTry;
            var other = stored[1].Scenario.Points.Single(p => p.Years == 5).ScenarioFundSizeTry;
            return ($"Senaryo A {Money(fund)} \u2044 {Money(other)} TRY.", [new ComparisonCitation("Senaryo A", 5, AssistantFigure.Scenario, fund)]);
        }));
        Assert.False(await ComparisonHasDataAsync(stored =>
        {
            var fund = stored[0].Scenario.Points.Single(p => p.Years == 5).ScenarioFundSizeTry;
            return ($"Yıl 5: {Money(fund)}\u0302 TRY.", [new ComparisonCitation("Senaryo A", 5, AssistantFigure.Scenario, fund)]);
        }));
    }
}
