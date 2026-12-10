using System.Globalization;
using System.Text.Json;
using Twin.Application;
using Twin.Domain;
using Twin.Simulation;

namespace Twin.Application.Tests;

/// <summary>
/// Spec 0016: the assistant answers a question about a comparison of 2-5 saved scenarios from their own inputs, stored engine results
/// and the engine's difference to the reference, or says there is no data. The provider is a scripted fake that records what it was sent.
/// </summary>
public class ComparisonAssistantTests
{
    private const string NoData = "Bu soruyu yanıtlayacak veri yok.";
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    private sealed class ScriptedClient(Func<ComparisonPrompt, CancellationToken, Task<ComparisonReply>> script) : IComparisonAssistantClient
    {
        public string Name => "scripted";

        public List<ComparisonPrompt> Prompts { get; } = [];

        public Task<ComparisonReply> AskAsync(ComparisonPrompt prompt, CancellationToken cancellationToken)
        {
            Prompts.Add(prompt);
            return script(prompt, cancellationToken);
        }
    }

    private static ScriptedClient Replying(string text, params ComparisonCitation[] citations) =>
        new((_, _) => Task.FromResult(new ComparisonReply(text, citations)));

    private static string Money(decimal value) => value.ToString("N2", CultureInfo.InvariantCulture);

    private static async Task<(InMemoryScenarioRepository Repo, List<Guid> Ids)> SeedAsync(params string[] rates)
    {
        var repo = new InMemoryScenarioRepository();
        var save = new SaveScenarioUseCase(repo, new FixedTimeProvider(Now));
        var ids = new List<Guid>();
        for (var i = 0; i < rates.Length; i++)
        {
            var saved = await save.ExecuteAsync(new SaveScenarioRequest($"Gizli ad {i}", new SimulationRequest("100000000", "50000", "200", rates[i])), CancellationToken.None);
            ids.Add(saved.Value!.Id);
        }

        return (repo, ids);
    }

    private static async Task<IReadOnlyList<ComparedScenario>> StoredAsync(InMemoryScenarioRepository repo, IReadOnlyList<Guid> ids) =>
        (await new CompareScenariosUseCase(repo).ExecuteAsync(ids, null, CancellationToken.None)).Value!.Scenarios;

    private static decimal Fund5(ComparedScenario c) => c.Scenario.Points.Single(p => p.Years == 5).ScenarioFundSizeTry;

    private static decimal Diff5(ComparedScenario c) => c.DifferenceToReference!.Single(d => d.Years == 5).DifferenceTry;

    private static AskComparisonAssistantUseCase UseCase(InMemoryScenarioRepository repo, IComparisonAssistantClient client, double timeoutSeconds = 5) =>
        new(new CompareScenariosUseCase(repo), client, new AssistantOptions(TimeSpan.FromSeconds(timeoutSeconds)));

    private static Task<Result<ComparisonAnswer>> Ask(AskComparisonAssistantUseCase useCase, IReadOnlyList<Guid> ids, string? question = "Hangi senaryo 5. yılda daha yüksek?") =>
        useCase.ExecuteAsync(new AskComparisonRequest(ids, question), CancellationToken.None);

    private static void AssertNoData(Result<ComparisonAnswer> result)
    {
        Assert.True(result.IsSuccess);
        Assert.False(result.Value!.HasData);
        Assert.Equal(NoData, result.Value.Text);
        Assert.Empty(result.Value.References);
    }

    private static string[] Codes(Result<ComparisonAnswer> r) => r.Errors.Select(e => $"{e.Field}:{e.Code}").ToArray();

    // AC-1
    [Fact]
    public async Task AskComparisonAssistantUseCase_Answers_With_Labelled_References_That_Equal_The_Stored_Results_And_Labels_Synthetic()
    {
        var (repo, ids) = await SeedAsync("0.20", "0.10");
        var stored = await StoredAsync(repo, ids);
        var a5 = Fund5(stored[0]);
        var b5 = Fund5(stored[1]);
        var client = Replying(
            $"Senaryo A, 5. yılda {Money(a5)} TRY; Senaryo B {Money(b5)} TRY.",
            new ComparisonCitation("Senaryo A", 5, AssistantFigure.Scenario, a5),
            new ComparisonCitation("Senaryo B", 5, AssistantFigure.Scenario, b5));

        var result = await Ask(UseCase(repo, client), ids);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value!.HasData);
        Assert.Equal(DataSource.Synthetic, result.Value.Source);
        Assert.Equal("scripted", result.Value.Provider);
        Assert.Equal(
            [new ComparisonCitation("Senaryo A", 5, AssistantFigure.Scenario, a5), new ComparisonCitation("Senaryo B", 5, AssistantFigure.Scenario, b5)],
            result.Value.References.ToArray());
    }

    [Fact]
    public async Task AskComparisonAssistantUseCase_Works_With_Five_Scenarios()
    {
        var (repo, ids) = await SeedAsync("0.20", "0.10", "0", "0.05", "0.15");
        var stored = await StoredAsync(repo, ids);
        var citations = stored.Select((c, i) => new ComparisonCitation($"Senaryo {(char)('A' + i)}", 5, AssistantFigure.Scenario, Fund5(c))).ToArray();
        var client = Replying("Beş senaryonun beşinci yıl fonları: " + string.Join(", ", citations.Select(c => $"{c.Label} {Money(c.ValueTry)} TRY")) + ".", citations);

        var result = await Ask(UseCase(repo, client), ids);

        Assert.True(result.Value!.HasData);
        Assert.Equal(5, result.Value.References.Count);
        Assert.Equal(["Senaryo A", "Senaryo B", "Senaryo C", "Senaryo D", "Senaryo E"], result.Value.References.Select(r => r.Label).ToArray());
    }

    [Fact]
    public async Task AskComparisonAssistantUseCase_Accepts_The_Engines_Difference_To_The_Reference_For_A_Non_Reference_Scenario()
    {
        var (repo, ids) = await SeedAsync("0.20", "0.10");
        var stored = await StoredAsync(repo, ids);
        var diff = Diff5(stored[1]);
        var client = Replying(
            $"Senaryo B, referansa göre 5. yılda {Money(diff)} TRY fark gösterir.",
            new ComparisonCitation("Senaryo B", 5, AssistantFigure.DifferenceToReference, diff));

        var result = await Ask(UseCase(repo, client), ids);

        Assert.True(result.Value!.HasData);
        Assert.Equal(AssistantFigure.DifferenceToReference, result.Value.References[0].Figure);
    }

    // AC-2
    [Theory]
    [InlineData("Fon 777.777.777 TRY olacak.")]
    [InlineData("Senaryo A için 5. yılda 123456 TRY.")]
    public async Task AskComparisonAssistantUseCase_Replaces_A_Text_With_A_Number_Outside_The_Scenarios_By_The_Fixed_No_Data_Answer(string text)
    {
        var (repo, ids) = await SeedAsync("0.20", "0.10");
        var stored = await StoredAsync(repo, ids);
        var client = Replying(text, new ComparisonCitation("Senaryo A", 5, AssistantFigure.Scenario, Fund5(stored[0])));

        AssertNoData(await Ask(UseCase(repo, client), ids));
    }

    // AC-3
    [Fact]
    public async Task AskComparisonAssistantUseCase_Refuses_The_Value_Of_A_Saved_Scenario_That_Was_Not_Selected()
    {
        var (repo, ids) = await SeedAsync("0.20", "0.10", "0.15");
        var all = await StoredAsync(repo, ids);
        var unselected = Fund5(all[2]);
        var selected = await StoredAsync(repo, ids.Take(2).ToList());
        Assert.DoesNotContain(unselected, HeldValues(selected)); // guard: the value is really not held by the selected two
        var client = Replying(
            $"Senaryo A {Money(Fund5(selected[0]))} TRY, ama başka bir senaryo {Money(unselected)} TRY.",
            new ComparisonCitation("Senaryo A", 5, AssistantFigure.Scenario, Fund5(selected[0])));

        AssertNoData(await Ask(UseCase(repo, client), ids.Take(2).ToList()));
    }

    [Theory]
    [InlineData("Senaryo B ile referans arasındaki fark yaklaşık %12 oranında.")]
    [InlineData("Senaryo A, Senaryo B'nin 1,17 katı.")]
    [InlineData("İki senaryonun toplamı 1.580.000.001 TRY.")]
    public async Task AskComparisonAssistantUseCase_Refuses_A_Derived_Number_The_Engine_Output_Does_Not_Hold(string text)
    {
        var (repo, ids) = await SeedAsync("0.20", "0.10");
        var stored = await StoredAsync(repo, ids);
        var client = Replying(text, new ComparisonCitation("Senaryo A", 5, AssistantFigure.Scenario, Fund5(stored[0])));

        AssertNoData(await Ask(UseCase(repo, client), ids));
    }

    [Fact]
    public async Task AskComparisonAssistantUseCase_Refuses_The_Difference_Between_Two_Non_Reference_Scenarios_The_Engine_Did_Not_Give()
    {
        var (repo, ids) = await SeedAsync("0.20", "0.10", "0.02");
        var stored = await StoredAsync(repo, ids);
        var bToC = Fund5(stored[1]) - Fund5(stored[2]);
        Assert.DoesNotContain(Math.Abs(bToC), HeldValues(stored)); // guard: the engine does not hold it
        var client = Replying(
            $"Senaryo B ile Senaryo C arasındaki fark {Money(Math.Abs(bToC))} TRY.",
            new ComparisonCitation("Senaryo B", 5, AssistantFigure.Scenario, Fund5(stored[1])));

        AssertNoData(await Ask(UseCase(repo, client), ids));
    }

    /// <summary>The values the answer may state, as absolute values: the number check compares by absolute value (spec 0009).</summary>
    private static HashSet<decimal> HeldValues(IReadOnlyList<ComparedScenario> compared)
    {
        var held = new HashSet<decimal>();
        foreach (var c in compared)
        {
            held.UnionWith([c.Scenario.InitialFundTry, c.Scenario.MemberCount, c.Scenario.MonthlyDuesTry, c.Scenario.DuesIncreaseRate]);
            foreach (var p in c.Scenario.Points)
            {
                held.UnionWith([p.Years, p.BaseFundSizeTry, p.ScenarioFundSizeTry, p.DifferenceTry]);
            }

            held.UnionWith(c.DifferenceToReference?.Select(d => d.DifferenceTry) ?? []);
        }

        return held.Select(Math.Abs).ToHashSet();
    }

    // AC-4
    [Fact]
    public async Task AskComparisonAssistantUseCase_Answers_No_Data_When_The_Provider_Names_No_Figure_Or_A_Label_Or_Value_That_Does_Not_Match()
    {
        var (repo, ids) = await SeedAsync("0.20", "0.10");
        var stored = await StoredAsync(repo, ids);
        var a5 = Fund5(stored[0]);
        var b5 = Fund5(stored[1]);
        var text = $"Senaryo A {Money(a5)} TRY.";

        ComparisonCitation[][] variants =
        [
            [],
            [new ComparisonCitation("Senaryo Z", 5, AssistantFigure.Scenario, a5)],
            [new ComparisonCitation("Senaryo A", 5, AssistantFigure.Scenario, a5 + 1)],
            [new ComparisonCitation("Senaryo A", 5, AssistantFigure.Scenario, b5)], // B's value under A's label
            [new ComparisonCitation("Senaryo A", 4, AssistantFigure.Scenario, a5)], // a year the engine does not store
            [new ComparisonCitation("Senaryo A", 5, AssistantFigure.DifferenceToReference, 0m)], // the reference has no difference to itself
            [new ComparisonCitation("senaryo a", 5, AssistantFigure.Scenario, a5)], // not an exact label
        ];
        foreach (var citations in variants)
        {
            AssertNoData(await Ask(UseCase(repo, Replying(text, citations)), ids));
        }
    }

    // VERIFY round 1: a null element in the citations list is an invalid citation, not a crash (it used to end as a 500).
    [Fact]
    public async Task AskComparisonAssistantUseCase_Answers_No_Data_When_A_Citation_In_The_List_Is_Null()
    {
        var (repo, ids) = await SeedAsync("0.20", "0.10");
        var stored = await StoredAsync(repo, ids);
        var valid = new ComparisonCitation("Senaryo A", 5, AssistantFigure.Scenario, Fund5(stored[0]));
        var text = $"Senaryo A {Money(valid.ValueTry)} TRY.";

        ComparisonCitation[][] variants = [[null!], [valid, null!], [null!, valid]];
        foreach (var citations in variants)
        {
            AssertNoData(await Ask(UseCase(repo, Replying(text, citations)), ids));
        }
    }

    // Review round 2 L-2: a citation whose label is null is an invalid citation too, not a crash.
    [Fact]
    public async Task AskComparisonAssistantUseCase_Answers_No_Data_When_A_Citation_Label_Is_Null()
    {
        var (repo, ids) = await SeedAsync("0.20", "0.10");
        var stored = await StoredAsync(repo, ids);
        var valid = new ComparisonCitation("Senaryo A", 5, AssistantFigure.Scenario, Fund5(stored[0]));
        var text = $"Senaryo A {Money(valid.ValueTry)} TRY.";

        ComparisonCitation[][] variants = [[valid with { Label = null! }], [valid, valid with { Label = null! }]];
        foreach (var citations in variants)
        {
            AssertNoData(await Ask(UseCase(repo, Replying(text, citations)), ids));
        }

        var right = await Ask(UseCase(repo, Replying(text, valid)), ids);
        Assert.True(right.Value!.HasData); // the valid citation alone holds up, so the refusals above are the null label's doing
    }

    // VERIFY round 1: a difference-to-reference citation is checked on its label, year and value together.
    [Fact]
    public async Task AskComparisonAssistantUseCase_Answers_No_Data_When_A_Difference_To_Reference_Citation_Does_Not_Match()
    {
        var (repo, ids) = await SeedAsync("0.20", "0.10");
        var stored = await StoredAsync(repo, ids);
        var diff5 = Diff5(stored[1]);
        var diff3 = stored[1].DifferenceToReference!.Single(d => d.Years == 3).DifferenceTry;
        Assert.NotEqual(diff5, diff3); // guard: the year decides which value is right
        var text = $"Senaryo B, referansa göre 5. yılda {Money(diff5)} TRY fark gösterir.";

        ComparisonCitation[][] variants =
        [
            [new ComparisonCitation("Senaryo B", 5, AssistantFigure.DifferenceToReference, diff5 + 1)], // a wrong value
            [new ComparisonCitation("Senaryo B", 4, AssistantFigure.DifferenceToReference, diff5)], // a year the engine does not give
            [new ComparisonCitation("Senaryo B", 3, AssistantFigure.DifferenceToReference, diff5)], // the year 5 value under year 3
            [new ComparisonCitation("Senaryo A", 5, AssistantFigure.DifferenceToReference, diff5)], // the reference has no difference to itself
        ];
        foreach (var citations in variants)
        {
            AssertNoData(await Ask(UseCase(repo, Replying(text, citations)), ids));
        }

        var right = await Ask(UseCase(repo, Replying(text, new ComparisonCitation("Senaryo B", 5, AssistantFigure.DifferenceToReference, diff5))), ids);
        Assert.True(right.Value!.HasData); // the same text with the right citation holds up, so the refusals above are the citation's doing
    }

    // VERIFY round 1: the base and difference figures are checked against the stored value too, not only the scenario figure.
    [Fact]
    public async Task AskComparisonAssistantUseCase_Answers_No_Data_When_A_Base_Or_Difference_Figure_Citation_Carries_Another_Value()
    {
        var (repo, ids) = await SeedAsync("0.20", "0.10");
        var stored = await StoredAsync(repo, ids);
        var p5 = stored[0].Scenario.Points.Single(p => p.Years == 5);
        Assert.NotEqual(p5.BaseFundSizeTry, p5.ScenarioFundSizeTry); // guard: the figures differ
        Assert.NotEqual(p5.DifferenceTry, p5.BaseFundSizeTry);
        var text = $"Senaryo A: taban {Money(p5.BaseFundSizeTry)} TRY, senaryo {Money(p5.ScenarioFundSizeTry)} TRY, fark {Money(p5.DifferenceTry)} TRY.";

        ComparisonCitation[][] variants =
        [
            [new ComparisonCitation("Senaryo A", 5, AssistantFigure.Base, p5.BaseFundSizeTry + 1)],
            [new ComparisonCitation("Senaryo A", 5, AssistantFigure.Difference, p5.DifferenceTry + 1)],
            [new ComparisonCitation("Senaryo A", 5, AssistantFigure.Base, p5.ScenarioFundSizeTry)], // the scenario value under the base figure
            [new ComparisonCitation("Senaryo A", 5, AssistantFigure.Difference, p5.BaseFundSizeTry)], // the base value under the difference figure
        ];
        foreach (var citations in variants)
        {
            AssertNoData(await Ask(UseCase(repo, Replying(text, citations)), ids));
        }

        var right = await Ask(
            UseCase(repo, Replying(
                text,
                new ComparisonCitation("Senaryo A", 5, AssistantFigure.Base, p5.BaseFundSizeTry),
                new ComparisonCitation("Senaryo A", 5, AssistantFigure.Difference, p5.DifferenceTry))),
            ids);
        Assert.True(right.Value!.HasData); // the right citations hold up, so the refusals above are the citations' doing
    }

    // VERIFY round 1: not only invented literals — the engine-true ratio and percentage between two selected scenarios are refused too,
    // because the engine does not hold them (only the differences to the reference are held).
    [Fact]
    public async Task AskComparisonAssistantUseCase_Refuses_The_True_Ratio_And_Percentage_Between_Two_Selected_Scenarios()
    {
        var (repo, ids) = await SeedAsync("0.20", "0.10");
        var stored = await StoredAsync(repo, ids);
        var a5 = Fund5(stored[0]);
        var b5 = Fund5(stored[1]);
        var held = HeldValues(stored);

        decimal[] exact = [b5 / a5, a5 / b5, ((b5 / a5) - 1m) * 100m, ((a5 / b5) - 1m) * 100m, b5 / a5 * 100m, a5 / b5 * 100m];
        var candidates = exact
            .SelectMany(v => new[] { Math.Round(v, 1), Math.Round(v, 2), Math.Round(v, 3) })
            .Select(Math.Abs)
            .Where(v => !held.Contains(v)) // a rounded value that happens to equal a held number would pass by coincidence: left out
            .Distinct()
            .ToList();
        Assert.True(candidates.Count >= 8, $"guard: only {candidates.Count} derived candidates are not held numbers");

        var turkish = CultureInfo.GetCultureInfo("tr-TR");
        foreach (var value in candidates)
        {
            foreach (var written in new[] { value.ToString("0.###", turkish), value.ToString("0.###", CultureInfo.InvariantCulture) })
            {
                var text = $"Senaryo B, Senaryo A'ya göre {written} oranında; yani yüzde {written}.";
                var citation = new ComparisonCitation("Senaryo A", 5, AssistantFigure.Scenario, a5);
                AssertNoData(await Ask(UseCase(repo, Replying(text, citation)), ids));
            }
        }
    }

    // AC-5
    [Fact]
    public async Task AskComparisonAssistantUseCase_Refuses_A_Selection_With_A_Real_Scenario_And_Never_Calls_The_Provider()
    {
        var (repo, ids) = await SeedAsync("0.20", "0.10");
        var s = (await repo.GetAsync(ids[1], CancellationToken.None))!;
        var real = new Scenario(Guid.NewGuid(), "Gerçek", s.CreatedUtc, DataSource.Real, s.InitialFundTry, s.MemberCount, s.MonthlyDuesTry, s.DuesIncreaseRate, s.Points);
        Assert.True(await repo.TryAddAsync(real, CancellationToken.None));
        var client = Replying("x");

        var first = await Ask(UseCase(repo, client), [ids[0], real.Id]);
        var second = await Ask(UseCase(repo, client), [real.Id, ids[0]]);
        var all = await Ask(UseCase(repo, client), [ids[0], ids[1], real.Id]);

        Assert.Equal(["ids:assistantRealData"], Codes(first));
        Assert.Equal(["ids:assistantRealData"], Codes(second));
        Assert.Equal(["ids:assistantRealData"], Codes(all));
        Assert.Empty(client.Prompts);
    }

    // AC-6
    [Fact]
    public async Task AskComparisonAssistantUseCase_Sends_The_Provider_Only_Labels_Inputs_Stored_Results_And_The_Engines_Differences()
    {
        var (repo, ids) = await SeedAsync("0.20", "0.10", "0");
        var stored = await StoredAsync(repo, ids);
        var client = Replying("Cevap yok.");

        await Ask(UseCase(repo, client), ids, "Soru bu");

        var prompt = Assert.Single(client.Prompts);
        Assert.Equal("Soru bu", prompt.Question);
        Assert.Equal(["Senaryo A", "Senaryo B", "Senaryo C"], prompt.Scenarios.Select(s => s.Label).ToArray());
        Assert.All(prompt.Scenarios, s => Assert.Matches(@"^\D+$", s.Label));
        for (var i = 0; i < 3; i++)
        {
            var sent = prompt.Scenarios[i];
            var held = stored[i].Scenario;
            Assert.Equal(held.InitialFundTry, sent.Facts.InitialFundTry);
            Assert.Equal(held.MemberCount, sent.Facts.MemberCount);
            Assert.Equal(held.MonthlyDuesTry, sent.Facts.MonthlyDuesTry);
            Assert.Equal(held.DuesIncreaseRate, sent.Facts.DuesIncreaseRate);
            Assert.Equal(
                held.Points.Select(p => new PointResult(p.Years, p.BaseFundSizeTry, p.ScenarioFundSizeTry, p.DifferenceTry)).ToArray(),
                sent.Facts.Points.ToArray());
        }

        Assert.Null(prompt.Scenarios[0].DifferenceToReference);
        Assert.Equal(stored[1].DifferenceToReference, prompt.Scenarios[1].DifferenceToReference);
        Assert.Equal(stored[2].DifferenceToReference, prompt.Scenarios[2].DifferenceToReference);

        var json = JsonSerializer.Serialize(prompt);
        Assert.DoesNotContain("Gizli ad", json);
        Assert.All(ids, id => Assert.DoesNotContain(id.ToString(), json));
        Assert.DoesNotContain("admin", json);
        Assert.Equal(["Question", "Scenarios"], typeof(ComparisonPrompt).GetProperties().Select(p => p.Name).Order().ToArray());
        Assert.Equal(["DifferenceToReference", "Facts", "Label"], typeof(ComparisonScenarioFacts).GetProperties().Select(p => p.Name).Order().ToArray());
    }

    // AC-7
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task AskComparisonAssistantUseCase_Rejects_An_Empty_Question_Without_Calling_The_Provider(string? question)
    {
        var (repo, ids) = await SeedAsync("0.20", "0.10");
        var client = Replying("x");

        var result = await Ask(UseCase(repo, client), ids, question);

        Assert.Equal(["question:required"], Codes(result));
        Assert.Empty(client.Prompts);
    }

    [Fact]
    public async Task AskComparisonAssistantUseCase_Accepts_Exactly_500_Characters_And_Rejects_501()
    {
        var (repo, ids) = await SeedAsync("0.20", "0.10");
        var client = Replying("x");

        var ok = await Ask(UseCase(repo, client), ids, new string('a', 500));
        var tooLong = await Ask(UseCase(repo, client), ids, new string('a', 501));

        Assert.True(ok.IsSuccess);
        Assert.Equal(["question:questionTooLong"], Codes(tooLong));
        Assert.Single(client.Prompts);
    }

    [Fact]
    public async Task AskComparisonAssistantUseCase_Applies_The_Comparison_Selection_Rules_And_Reports_An_Unknown_Scenario_Without_Calling_The_Provider()
    {
        var (repo, ids) = await SeedAsync("0.20", "0.10");
        var client = Replying("x");
        var useCase = UseCase(repo, client);

        Assert.Equal(["ids:comparisonTooFew"], Codes(await Ask(useCase, [ids[0]])));
        Assert.Equal(["ids:comparisonTooFew"], Codes(await Ask(useCase, [])));
        Assert.Equal(["ids:comparisonTooMany"], Codes(await Ask(useCase, Enumerable.Range(0, 6).Select(_ => Guid.NewGuid()).ToList())));
        Assert.Equal(["ids:comparisonDuplicate"], Codes(await Ask(useCase, [ids[0], ids[0]])));
        Assert.Equal(["ids:notFound"], Codes(await Ask(useCase, [ids[0], Guid.NewGuid()])));
        Assert.Empty(client.Prompts);
    }

    // AC-8
    [Fact]
    public async Task AskComparisonAssistantUseCase_Reports_A_Provider_Failure_Without_A_Partial_Answer_Or_Detail()
    {
        var (repo, ids) = await SeedAsync("0.20", "0.10");
        var client = new ScriptedClient((_, _) => throw new InvalidOperationException("secret-provider-detail Host=db.internal"));

        var result = await Ask(UseCase(repo, client), ids);

        Assert.False(result.IsSuccess);
        Assert.Equal(["assistant:assistantUnavailable"], Codes(result));
        Assert.DoesNotContain("secret", string.Join(' ', result.Errors.Select(e => e.Code + e.Field)));
    }

    [Fact]
    public async Task AskComparisonAssistantUseCase_Reports_A_Provider_Timeout_As_Unavailable()
    {
        var (repo, ids) = await SeedAsync("0.20", "0.10");
        var client = new ScriptedClient(async (_, token) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(30), token);
            return new ComparisonReply("zu spät", []);
        });

        var result = await Ask(UseCase(repo, client, timeoutSeconds: 0.05), ids);

        Assert.Equal(["assistant:assistantUnavailable"], Codes(result));
    }

    [Fact]
    public async Task AskComparisonAssistantUseCase_Gives_Up_On_A_Provider_That_Ignores_The_Cancellation_Token()
    {
        var (repo, ids) = await SeedAsync("0.20", "0.10");
        var never = new TaskCompletionSource<ComparisonReply>();
        var client = new ScriptedClient((_, _) => never.Task);

        var ask = Ask(UseCase(repo, client, timeoutSeconds: 0.05), ids);
        var finished = await Task.WhenAny(ask, Task.Delay(TimeSpan.FromSeconds(10)));

        Assert.Same(ask, finished);
        Assert.Equal(["assistant:assistantUnavailable"], Codes(await ask));
    }

    [Fact]
    public async Task AskComparisonAssistantUseCase_Passes_On_A_Cancellation_The_Caller_Asked_For()
    {
        var (repo, ids) = await SeedAsync("0.20", "0.10");
        using var cts = new CancellationTokenSource();
        var client = new ScriptedClient(async (_, token) =>
        {
            await cts.CancelAsync();
            await Task.Delay(TimeSpan.FromSeconds(30), token);
            return new ComparisonReply("x", []);
        });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => UseCase(repo, client).ExecuteAsync(new AskComparisonRequest(ids, "Soru"), cts.Token));
    }

    [Fact]
    public async Task AskComparisonAssistantUseCase_Replaces_A_Text_Over_The_Length_Limit_By_The_No_Data_Answer()
    {
        var (repo, ids) = await SeedAsync("0.20", "0.10");
        var stored = await StoredAsync(repo, ids);
        var a5 = Fund5(stored[0]);
        var longText = new string('a', AskAssistantUseCase.MaxReplyLength + 1);
        var atLimit = new string('a', AskAssistantUseCase.MaxReplyLength);
        var citation = new ComparisonCitation("Senaryo A", 5, AssistantFigure.Scenario, a5);

        AssertNoData(await Ask(UseCase(repo, Replying(longText, citation)), ids));
        Assert.True((await Ask(UseCase(repo, Replying(atLimit, citation)), ids)).Value!.HasData);
    }

    // AC-9
    [Fact]
    public async Task AskComparisonAssistantUseCase_Changes_Nothing_In_The_Repository()
    {
        var (repo, ids) = await SeedAsync("0.20", "0.10");
        var before = repo.Count;
        var storedBefore = JsonSerializer.Serialize((await StoredAsync(repo, ids)).Select(c => c.Scenario));

        await Ask(UseCase(repo, Replying("Cevap yok.")), ids);

        Assert.Equal(before, repo.Count);
        Assert.Equal(storedBefore, JsonSerializer.Serialize((await StoredAsync(repo, ids)).Select(c => c.Scenario)));
    }
}
