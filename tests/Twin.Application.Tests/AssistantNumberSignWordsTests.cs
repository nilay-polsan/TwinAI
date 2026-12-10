using System.Globalization;
using Twin.Application;
using Twin.Domain;
using Twin.Simulation;

namespace Twin.Application.Tests;

/// <summary>
/// Spec 0021: the number check reads an explicit sign and a number written in words. The scenario below is built by hand so that the
/// stored values are known: the third-year difference is negative (-50,000,000), the fifth-year difference is positive (75,000,000), the
/// first-year difference is zero, and no stored value is 100,000,000, 1,000,000 or 2,000. The provider is a scripted fake.
/// </summary>
public class AssistantNumberSignWordsTests
{
    private const string NoData = "Bu soruyu yanıtlayacak veri yok.";
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    private sealed class ScriptedClient(Func<AssistantPrompt, CancellationToken, Task<AssistantReply>> script) : IAssistantClient
    {
        public string Name => "scripted";

        public List<AssistantPrompt> Prompts { get; } = [];

        public Task<AssistantReply> AskAsync(AssistantPrompt prompt, CancellationToken cancellationToken)
        {
            Prompts.Add(prompt);
            return script(prompt, cancellationToken);
        }
    }

    private sealed class ScriptedComparisonClient(string text, params ComparisonCitation[] citations) : IComparisonAssistantClient
    {
        public string Name => "scripted";

        public Task<ComparisonReply> AskAsync(ComparisonPrompt prompt, CancellationToken cancellationToken) =>
            Task.FromResult(new ComparisonReply(text, citations));
    }

    private static readonly AssistantCitation Year3Difference = new(3, AssistantFigure.Difference, -50_000_000m);

    private static async Task<(InMemoryScenarioRepository Repo, Scenario Scenario)> SeedAsync()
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
        return (repo, scenario);
    }

    private static async Task<(Result<AssistantAnswer> Result, ScriptedClient Client)> AskAsync(string text)
    {
        var (repo, scenario) = await SeedAsync();
        var client = new ScriptedClient((_, _) => Task.FromResult(new AssistantReply(text, [Year3Difference])));
        var useCase = new AskAssistantUseCase(repo, client, new AssistantOptions(TimeSpan.FromSeconds(5)));
        var result = await useCase.ExecuteAsync(new AskAssistantRequest(scenario.Id, "Üçüncü yıl fark ne?"), CancellationToken.None);
        return (result, client);
    }

    private static async Task AssertAccepted(string text)
    {
        var (result, _) = await AskAsync(text);
        Assert.True(result.IsSuccess);
        Assert.True(result.Value!.HasData, $"'{text}' should be accepted");
    }

    private static async Task AssertRefused(string text)
    {
        var (result, _) = await AskAsync(text);
        Assert.True(result.IsSuccess);
        Assert.False(result.Value!.HasData, $"'{text}' should be refused");
        Assert.Equal(NoData, result.Value.Text);
        Assert.Empty(result.Value.References);
    }

    // AC-1
    [Theory]
    [InlineData("Fark -50.000.000 TRY.")]
    [InlineData("Fark −50.000.000 TRY.")]
    [InlineData("Fark (-50.000.000) TRY.")]
    [InlineData("Fark \u207B50.000.000 TRY.")]
    [InlineData("Fark \u279650.000.000 TRY.")]
    [InlineData("Fark －50.000.000 TRY.")]
    [InlineData("Fark ﹣50.000.000 TRY.")]
    [InlineData("Fark +75.000.000 TRY.")]
    [InlineData("-50.000.000 TRY.")]
    [InlineData("Fark **-50.000.000** TRY.")]
    [InlineData("Fark:-50.000.000 TRY.")]
    [InlineData("| Fark | -50.000.000 |")]
    [InlineData("| Fark | +75.000.000 |")]
    [InlineData("Fark=−50.000.000 TRY.")]
    public async Task Single_Accepts_An_Explicit_Sign_That_Matches_The_Stored_Value(string text) => await AssertAccepted(text);

    // AC-2
    [Theory]
    [InlineData("Fark -820.000.000 TRY.")]
    [InlineData("Fark −820.000.000 TRY.")]
    [InlineData("Fark -75.000.000 TRY.")]
    [InlineData("Fark +50.000.000 TRY.")]
    [InlineData("Fark \"-75.000.000\" TRY.")]
    [InlineData("Fark \u207B820.000.000 TRY.")]
    [InlineData("Fark \u2796820.000.000 TRY.")]
    [InlineData("Fark －75.000.000 TRY.")]
    [InlineData("Fark ﹣820.000.000 TRY.")]
    [InlineData("Fark **-820.000.000** TRY.")]
    [InlineData("Fark:-75.000.000 TRY.")]
    [InlineData("Fark:+50.000.000 TRY.")]
    [InlineData("| Fark | -75.000.000 |")]
    [InlineData("Fon=-820.000.000 TRY.")]
    [InlineData("Fark ~-75.000.000 TRY.")]
    [InlineData("Fark >-820.000.000 TRY.")]
    [InlineData("Fark /-75.000.000 TRY.")]
    [InlineData("Fark |-75.000.000| TRY.")]
    public async Task Single_Refuses_An_Explicit_Sign_That_Contradicts_The_Stored_Value(string text) => await AssertRefused(text);

    // AC-3
    [Theory]
    [InlineData("Fark 50.000.000 TRY eksik.")]
    [InlineData("Taban 820.000.000, senaryo 770.000.000, fark 50.000.000 TRY eksik.")]
    public async Task Single_Accepts_An_Unsigned_Number_Whose_Stored_Value_Is_Negative(string text) => await AssertAccepted(text);

    // AC-4: a mark that is not attached to the digits, or touches a letter or a digit on its left, or is an en dash, is not a sign: the
    // number is compared by its absolute value, exactly as before. (Any other character on its left, a colon, an equals sign or a
    // markdown asterisk, does not hide the sign: amendment A-3.)
    [Theory]
    [InlineData("Fon - 820.000.000 TRY.")]
    [InlineData("Fon \u2011820.000.000 TRY.")]
    [InlineData("Fon –820.000.000 TRY.")]
    [InlineData("Fon ‐820.000.000 TRY.")]
    [InlineData("Fon ‒820.000.000 TRY.")]
    [InlineData("Senaryo-820.000.000 TRY.")]
    [InlineData("Yıl-3 sonunda fon 820.000.000 TRY.")]
    public async Task Single_Keeps_Todays_Result_For_Marks_That_Are_Not_A_Sign(string text) => await AssertAccepted(text);

    [Theory]
    [InlineData("Q3-2026 fon 820.000.000 TRY.")]
    [InlineData("Yıl 3 -820.000.000 TRY.")]
    [InlineData("Fon 3 + 5 TRY.")]
    public async Task Single_Keeps_Todays_Refusal_For_A_Mark_Between_Two_Numbers(string text) => await AssertRefused(text);

    [Theory]
    [InlineData("Birinci yıl fark -0 TRY.")]
    [InlineData("Birinci yıl fark +0 TRY.")]
    [InlineData("Birinci yıl fark 0 TRY.")]
    public async Task Single_Treats_A_Zero_As_Having_No_Sign(string text) => await AssertAccepted(text);

    // AC-5
    private static async Task<(InMemoryScenarioRepository Repo, List<Guid> Ids, IReadOnlyList<ComparedScenario> Stored)> SeedComparisonAsync()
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
        return (repo, ids, stored);
    }

    private static string Money(decimal value) => value.ToString("N2", CultureInfo.InvariantCulture);

    private static async Task<bool> ComparisonHasDataAsync(string text, params ComparisonCitation[] citations)
    {
        var (repo, ids, _) = await SeedComparisonAsync();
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

    [Fact]
    public async Task Comparison_Applies_The_Same_Sign_Rules()
    {
        var (_, _, stored) = await SeedComparisonAsync();
        var fund = stored[0].Scenario.Points.Single(p => p.Years == 5).ScenarioFundSizeTry;
        var diff = stored[1].DifferenceToReference!.Single(d => d.Years == 5).DifferenceTry;
        Assert.True(diff < 0, "the second scenario must end below the reference for this test");
        var diffCitation = new ComparisonCitation("Senaryo B", 5, AssistantFigure.DifferenceToReference, diff);
        var fundCitation = new ComparisonCitation("Senaryo A", 5, AssistantFigure.Scenario, fund);

        Assert.True(await ComparisonHasDataAsync($"Senaryo B, 5. yılda -{Money(-diff)} TRY fark gösterir.", diffCitation));
        Assert.True(await ComparisonHasDataAsync($"Senaryo B, 5. yılda −{Money(-diff)} TRY fark gösterir.", diffCitation));
        Assert.True(await ComparisonHasDataAsync($"Senaryo B, 5. yılda {Money(-diff)} TRY eksik.", diffCitation));
        Assert.False(await ComparisonHasDataAsync($"Senaryo B, 5. yılda +{Money(-diff)} TRY fark gösterir.", diffCitation));
        Assert.False(await ComparisonHasDataAsync($"Senaryo A, 5. yılda -{Money(fund)} TRY.", fundCitation));
        Assert.True(await ComparisonHasDataAsync($"Senaryo A, 5. yılda –{Money(fund)} TRY.", fundCitation));
    }

    [Fact]
    public async Task Comparison_Applies_The_Same_Word_Rules()
    {
        var (_, _, stored) = await SeedComparisonAsync();
        var fund = stored[0].Scenario.Points.Single(p => p.Years == 5).ScenarioFundSizeTry;
        var fundCitation = new ComparisonCitation("Senaryo A", 5, AssistantFigure.Scenario, fund);

        // The initial fund of both scenarios is 100,000,000: written in words it is a stored value.
        Assert.True(await ComparisonHasDataAsync($"Başlangıç fonu yüz milyon TRY; Senaryo A, 5. yılda {Money(fund)} TRY.", fundCitation));
        Assert.False(await ComparisonHasDataAsync($"Senaryo A, 5. yılda {Money(fund)} TRY; üç yüz yirmi dört milyon TRY de var.", fundCitation));
    }

    // AC-6
    [Theory]
    [InlineData("Üçüncü yıl taban sekiz yüz yirmi milyon TRY.")]
    [InlineData("Birinci yıl fon yüz on milyon TRY.")]
    [InlineData("Üye sayısı elli bin.")]
    [InlineData("Aylık aidat iki yüz TRY.")]
    [InlineData("Başlangıç fonu doksan milyon TRY.")]
    [InlineData("Üye sayısı elli bini aşıyor.")]
    [InlineData("UYE SAYISI ELLI BIN.")]
    [InlineData("Üye sayısı ELLİ BİN.")]
    [InlineData("Üye sayısı elli\u034Fbin.")]
    [InlineData("Üye sayısı elli\u3164bin.")]
    [InlineData("Üçüncü yıl taban sekiz yu\u0308z yirmi milyon TRY.")]
    [InlineData("Üye sayısı elli bin; aidat I\u0307KI\u0307 YU\u0308Z TRY.")]
    [InlineData("Taban bir milyar iki yüz milyon TRY.")]
    [InlineData("Senaryo bir milyar iki yüz yetmiş beş milyon TRY.")]
    public async Task Single_Accepts_A_Number_Phrase_Equal_To_A_Stored_Value(string text) => await AssertAccepted(text);

    [Theory]
    [InlineData("Fon yüz milyon TRY olacak.")]
    [InlineData("Fon bir milyon TRY olacak.")]
    [InlineData("Fon iki bin TRY olacak.")]
    [InlineData("Fon kırk beş TRY olacak.")]
    [InlineData("Fon yüz TRY olacak.")]
    [InlineData("Fon sekiz yüz yirmi milyon bir TRY olacak.")]
    [InlineData("Fon yüz yüz TRY olacak.")]
    [InlineData("Fon bin milyon TRY olacak.")]
    [InlineData("Fon sekiz yüz yirmi milyon ve yüz bin TRY olacak.")]
    public async Task Single_Refuses_A_Number_Phrase_The_Scenario_Does_Not_Hold(string text) => await AssertRefused(text);

    // AC-7
    [Theory]
    [InlineData("Fon yüz milyonu aşacak.")]
    [InlineData("Fon yüz milyonluk bir değer.")]
    [InlineData("Fon yüz milyondan fazla.")]
    [InlineData("FON YÜZ MİLYON TRY.")]
    [InlineData("Fon Yüz Milyon TRY.")]
    [InlineData("Fon iki milyara ulaşır.")]
    [InlineData("Fon iki milyonluk bir hedef.")]
    [InlineData("Fon iki milyonunu aşar.")]
    [InlineData("Fon iki milyonunun üstünde.")]
    [InlineData("Fon iki milyonuna ulaşır.")]
    [InlineData("Fon iki milyarını aşar.")]
    [InlineData("Fon otuz bine ulaşır.")]
    [InlineData("Fon iki binlik bir artış.")]
    [InlineData("Fon yüzlük notlarla ödenir.")]
    [InlineData("FON KIRK BEŞ TRY.")]
    [InlineData("FON IKI MILYON TRY.")]
    [InlineData("FON ON MILYON TRY.")]
    [InlineData("FON MILYON TRY.")]
    [InlineData("FON OTUZ BIN TRY.")]
    [InlineData("Fon yu\u0308z milyon TRY.")]
    [InlineData("FON YÜZ MI\u0307LYON TRY.")]
    [InlineData("FON \uFF2D\uFF29\uFF2C\uFF39\uFF2F\uFF2E TRY.")]
    [InlineData("Fon u\u0308c\u0327 yu\u0308z TRY.")]
    [InlineData("Fon do\u0308rt yüz TRY.")]
    [InlineData("Fon yüz\u200Bmilyon TRY.")]
    [InlineData("Fon yüz\u00ADmilyon TRY.")]
    [InlineData("Fon mil\u00ADyon TRY.")]
    [InlineData("Fon yüz\u034Fmilyon TRY.")]
    [InlineData("Fon yüz\uFE0Fmilyon TRY.")]
    [InlineData("Fon yüz\u3164milyon TRY.")]
    [InlineData("Fon yüz\u115Fmilyon TRY.")]
    [InlineData("Fon yüz\u1160milyon TRY.")]
    [InlineData("Fon yüz\uFFA0milyon TRY.")]
    [InlineData("Fon yüz\u2800milyon TRY.")]
    [InlineData("Fon bir milyonu geçer.")]
    public async Task Single_Reads_Inflected_And_Upper_Case_Magnitude_Words(string text) => await AssertRefused(text);

    // "i" + U+0307 (the non-Turkish lowercase of İ) splits "iki" in the spaced reading, so "iki yüz" (200, held) is refused: the safe side.
    [Fact]
    public async Task Single_Refuses_Lowercase_Dotted_I_Split_By_A_Combining_Dot_Even_When_The_Phrase_Is_Held() =>
        await AssertRefused("Aylık aidat i" + (char)0x0307 + "ki yüz TRY.");

    // A text that is not valid UTF-16 (a lone surrogate) cannot be read and is refused, never an error. Built at run time: a theory argument
    // would not carry the lone surrogate through the test runner.
    [Fact]
    public async Task Single_Refuses_A_Text_That_Is_Not_Valid_Utf16() => await AssertRefused("Fon " + (char)0xD800 + " TRY.");

    // The word scan relies on the host's string normalization (ICU or NLS). A host that does not really normalize (for example one running in
    // the invariant globalization mode) would read decomposed and fullwidth letters as they are: this test fails there, loudly, instead of
    // letting the check go quiet. The catch around Normalize in the word scan fails closed but cannot be pinned without a seam.
    [Fact]
    public void Host_Normalization_Composes_Decomposed_And_Fullwidth_Letters()
    {
        Assert.Equal("M", "\uFF2D".Normalize(System.Text.NormalizationForm.FormKC));
        Assert.Equal("\u00FC", "u\u0308".Normalize(System.Text.NormalizationForm.FormKC));
        Assert.Equal("\u0130", "I\u0307".Normalize(System.Text.NormalizationForm.FormKC));
    }

    // AC-8: words that are not numbers, and the known limit (a single small number word is not checked).
    [Theory]
    [InlineData("Aidat artışı yüzde 20.")]
    [InlineData("Bu yüzünden fon değişir.")]
    [InlineData("Binlerce üye etkilenir.")]
    [InlineData("Bir fark var.")]
    [InlineData("Altı ay sonra bakılır.")]
    [InlineData("Yedi gün sürer.")]
    [InlineData("Bir iki gün içinde.")]
    [InlineData("İki üç ay sürer.")]
    [InlineData("Milyonlarca lira gibi görünür.")]
    [InlineData("Fon dort yuz TRY olur.")]
    [InlineData("Fon uc yuz TRY olur.")]
    [InlineData("FON KIRK BES TRY olur.")]
    [InlineData("Milyarder ve milyarderler.")]
    [InlineData("Bina yüksek, bindi, binek, binalar.")]
    [InlineData("Milyoner ve milyonerler.")]
    public async Task Single_Does_Not_Touch_Ordinary_Words(string text) => await AssertAccepted(text);

    // AC-9: "820 milyon" is not read as a value: 820 is compared on its own, as before, and is not held.
    [Theory]
    [InlineData("Fon 820 milyon TRY.")]
    [InlineData("Fon 250 bin TRY.")]
    [InlineData("Fon 5 milyon TRY.")]
    public async Task Single_Still_Refuses_A_Digit_Number_Followed_By_A_Magnitude_Word(string text) => await AssertRefused(text);

    // AC-10
    [Fact]
    public async Task Single_Sends_The_Provider_The_Same_Content()
    {
        var (result, client) = await AskAsync("Fon yüz milyon TRY olacak.");

        Assert.False(result.Value!.HasData);
        var prompt = Assert.Single(client.Prompts);
        Assert.Equal("Üçüncü yıl fark ne?", prompt.Question);
        Assert.Equal(90_000_000m, prompt.Facts.InitialFundTry);
        Assert.Equal(50_000, prompt.Facts.MemberCount);
        Assert.Equal([0m, -50_000_000m, 75_000_000m], prompt.Facts.Points.Select(p => p.DifferenceTry).ToArray());
    }
}
