using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Twin.Application;
using Twin.Domain;

namespace Twin.Web.IntegrationTests;

/// <summary>
/// Spec 0016: the comparison assistant endpoint on the real application and a real PostgreSQL database. The shipped provider is the offline
/// fake; where a test needs a provider that fails or counts its calls, it swaps in a scripted one.
/// </summary>
[Collection(PostgresCollection.Name)]
[Trait("Category", "Integration")]
public class ComparisonAssistantApiTests(PostgresFixture postgres)
{
    private const string Question = "Hangi senaryo 5. yılda daha yüksek?";
    private const string Path = "/api/assistant/compare";

    private sealed class CountingClient(Func<ComparisonPrompt, ComparisonReply>? reply = null, Exception? fail = null) : IComparisonAssistantClient
    {
        public string Name => "counting";

        public int Calls { get; private set; }

        public Task<ComparisonReply> AskAsync(ComparisonPrompt prompt, CancellationToken cancellationToken)
        {
            Calls++;
            return fail is not null ? throw fail : Task.FromResult(reply!(prompt));
        }
    }

    private static object Input(string rate) => new { initialFundTry = "100000000", memberCount = "50000", monthlyDuesTry = "200", duesIncreaseRate = rate };

    private async Task<(TwinFactory Factory, ApiClient Client, Guid[] Ids)> StartAsync(IComparisonAssistantClient? provider = null, bool signedIn = true)
    {
        var factory = new TwinFactory(
            await postgres.CreateDatabaseAsync(),
            configureServices: provider is null ? null : services => services.AddSingleton(provider));
        var client = new ApiClient(factory.CreateClient());
        if (!signedIn)
        {
            return (factory, client, [Guid.NewGuid(), Guid.NewGuid()]);
        }

        Assert.Equal(HttpStatusCode.OK, (await client.LoginAsync()).StatusCode);
        var ids = new List<Guid>();
        foreach (var (name, rate) in new[] { ("Gizli senaryo adı A", "0.20"), ("Gizli senaryo adı B", "0.10"), ("Gizli senaryo adı C", "0.05") })
        {
            var saved = await client.PostAsync("/api/scenarios", new { name, input = Input(rate) });
            Assert.Equal(HttpStatusCode.Created, saved.StatusCode);
            using var doc = await ApiClient.Json(saved);
            ids.Add(doc.RootElement.GetProperty("id").GetGuid());
        }

        return (factory, client, ids.ToArray());
    }

    private static async Task<Guid> AddRealScenarioAsync(TwinFactory factory, Guid syntheticId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IScenarioRepository>();
        var s = (await repository.GetAsync(syntheticId, CancellationToken.None))!;
        var real = new Scenario(Guid.NewGuid(), "Gerçek", s.CreatedUtc, DataSource.Real, s.InitialFundTry, s.MemberCount, s.MonthlyDuesTry, s.DuesIncreaseRate, s.Points);
        Assert.True(await repository.TryAddAsync(real, CancellationToken.None));
        return real.Id;
    }

    private static Task<HttpResponseMessage> AskAsync(ApiClient client, IEnumerable<object> ids, string? question = Question) =>
        client.PostAsync(Path, new { ids = ids.Select(i => i.ToString()).ToArray(), question });

    private static ComparisonReply CitesEveryScenario(ComparisonPrompt p, string text)
    {
        var citations = p.Scenarios
            .Select(s => new ComparisonCitation(s.Label, 5, AssistantFigure.Scenario, s.Facts.Points.Single(x => x.Years == 5).ScenarioFundSizeTry))
            .ToArray();
        return new ComparisonReply(text, citations);
    }

    // AC-1
    [Fact]
    public async Task Comparison_Assistant_Answers_With_Labelled_Figures_From_The_Stored_Scenarios_Labelled_Synthetic_And_Fake()
    {
        var (factory, client, ids) = await StartAsync();
        await using var _ = factory;

        var response = await AskAsync(client, ids.Take(2).Cast<object>());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var answer = await ApiClient.Json(response);
        Assert.True(answer.RootElement.GetProperty("hasData").GetBoolean());
        Assert.Equal("Synthetic", answer.RootElement.GetProperty("source").GetString());
        Assert.Equal("fake", answer.RootElement.GetProperty("provider").GetString());
        Assert.Contains("TRY", answer.RootElement.GetProperty("text").GetString());
        var references = answer.RootElement.GetProperty("references").EnumerateArray().ToList();
        Assert.Equal(["Senaryo A", "Senaryo B"], references.Select(r => r.GetProperty("scenario").GetString()!).ToArray());
        for (var i = 0; i < 2; i++)
        {
            using var scenario = await ApiClient.Json(await client.GetAsync($"/api/scenarios/{ids[i]}"));
            var last = scenario.RootElement.GetProperty("points").EnumerateArray().MaxBy(p => p.GetProperty("years").GetInt32());
            Assert.Equal(last.GetProperty("years").GetInt32(), references[i].GetProperty("years").GetInt32());
            Assert.Equal("scenario", references[i].GetProperty("figure").GetString());
            Assert.Equal(last.GetProperty("scenarioFundSizeTry").GetString(), references[i].GetProperty("valueTry").GetString());
        }
    }

    // AC-2 end to end
    [Fact]
    public async Task Comparison_Assistant_Replaces_A_Provider_Text_With_A_Foreign_Number_By_The_Fixed_No_Data_Answer()
    {
        var provider = new CountingClient(p => CitesEveryScenario(p, "Fon 777.777.777 TRY olacak."));
        var (factory, client, ids) = await StartAsync(provider);
        await using var _ = factory;

        using var answer = await ApiClient.Json(await AskAsync(client, ids.Take(2).Cast<object>()));

        Assert.False(answer.RootElement.GetProperty("hasData").GetBoolean());
        Assert.Equal("Bu soruyu yanıtlayacak veri yok.", answer.RootElement.GetProperty("text").GetString());
        Assert.Equal(0, answer.RootElement.GetProperty("references").GetArrayLength());
        Assert.DoesNotContain("777", answer.RootElement.GetRawText());
    }

    // AC-5
    [Fact]
    public async Task Comparison_Assistant_Refuses_A_Selection_With_A_Real_Scenario_With_409_And_Never_Calls_The_Provider()
    {
        var provider = new CountingClient(_ => new ComparisonReply("x", []));
        var (factory, client, ids) = await StartAsync(provider);
        await using var _ = factory;
        var realId = await AddRealScenarioAsync(factory, ids[0]);

        var response = await AskAsync(client, [ids[1], realId]);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        using var problem = await ApiClient.Json(response);
        Assert.Equal("assistantRealData", problem.RootElement.GetProperty("code").GetString());
        Assert.Equal(0, provider.Calls);
    }

    // AC-6 end to end: what the provider gets carries no scenario name, id or user.
    [Fact]
    public async Task Comparison_Assistant_Sends_The_Provider_No_Scenario_Name_Id_Or_User()
    {
        ComparisonPrompt? seen = null;
        var provider = new CountingClient(p =>
        {
            seen = p;
            return new ComparisonReply("Cevap yok.", []);
        });
        var (factory, client, ids) = await StartAsync(provider);
        await using var _ = factory;

        await AskAsync(client, ids.Cast<object>(), "Soru bu");

        Assert.NotNull(seen);
        var sent = JsonSerializer.Serialize(seen);
        Assert.DoesNotContain("Gizli senaryo adı", sent);
        Assert.All(ids, id => Assert.DoesNotContain(id.ToString(), sent));
        Assert.DoesNotContain("admin", sent);
        Assert.Equal(["Senaryo A", "Senaryo B", "Senaryo C"], seen!.Scenarios.Select(s => s.Label).ToArray());
        Assert.All(seen.Scenarios, s => Assert.Equal(3, s.Facts.Points.Count));
        Assert.Null(seen.Scenarios[0].DifferenceToReference);
        Assert.NotNull(seen.Scenarios[1].DifferenceToReference);
    }

    // AC-7
    [Theory]
    [InlineData(null, "required")]
    [InlineData("", "required")]
    [InlineData("   ", "required")]
    public async Task Comparison_Assistant_Rejects_An_Empty_Question_With_The_Right_Field_And_Code(string? question, string code)
    {
        var (factory, client, ids) = await StartAsync();
        await using var _ = factory;

        var response = await AskAsync(client, ids.Take(2).Cast<object>(), question);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var problem = await ApiClient.Json(response);
        Assert.Equal(code, problem.RootElement.GetProperty("codes").GetProperty("question")[0].GetString());
        Assert.Equal("Soru boş bırakılamaz.", problem.RootElement.GetProperty("errors").GetProperty("question")[0].GetString());
    }

    [Fact]
    public async Task Comparison_Assistant_Accepts_500_Characters_And_Rejects_501()
    {
        var (factory, client, ids) = await StartAsync();
        await using var _ = factory;

        var ok = await AskAsync(client, ids.Take(2).Cast<object>(), new string('a', 500));
        var tooLong = await AskAsync(client, ids.Take(2).Cast<object>(), new string('a', 501));

        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
        using var problem = await ApiClient.Json(tooLong);
        Assert.Equal("questionTooLong", problem.RootElement.GetProperty("codes").GetProperty("question")[0].GetString());
    }

    [Fact]
    public async Task Comparison_Assistant_Applies_The_Comparison_Selection_Rules_In_The_Ids_Field()
    {
        var (factory, client, ids) = await StartAsync();
        await using var _ = factory;

        async Task<string> CodeOf(HttpResponseMessage response)
        {
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            using var problem = await ApiClient.Json(response);
            return problem.RootElement.GetProperty("codes").GetProperty("ids")[0].GetString()!;
        }

        Assert.Equal("comparisonTooFew", await CodeOf(await AskAsync(client, [ids[0]])));
        Assert.Equal("comparisonTooFew", await CodeOf(await client.PostAsync(Path, new { question = Question })));
        Assert.Equal("comparisonTooMany", await CodeOf(await AskAsync(client, Enumerable.Range(0, 6).Select(_ => (object)Guid.NewGuid()))));
        Assert.Equal("comparisonDuplicate", await CodeOf(await AskAsync(client, [ids[0], ids[0]])));
        Assert.Equal("comparisonInvalidId", await CodeOf(await AskAsync(client, ["not-a-guid", ids[0]])));
    }

    // AC-7
    [Fact]
    public async Task Comparison_Assistant_Answers_404_For_An_Unknown_Scenario_401_Without_Login_And_400_Without_The_Csrf_Token()
    {
        var (factory, client, ids) = await StartAsync();
        await using var _ = factory;
        var anonymous = new ApiClient(factory.CreateClient());

        Assert.Equal(HttpStatusCode.NotFound, (await AskAsync(client, [ids[0], Guid.NewGuid()])).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await AskAsync(anonymous, ids.Take(2).Cast<object>())).StatusCode);
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await client.PostAsync(Path, new { ids = ids.Take(2).Select(i => i.ToString()).ToArray(), question = Question }, withCsrf: false)).StatusCode);
    }

    // AC-8
    [Fact]
    public async Task Comparison_Assistant_Answers_503_Without_Internal_Detail_When_The_Provider_Fails()
    {
        var provider = new CountingClient(fail: new InvalidOperationException("secret-provider-detail Host=db.internal Password=hunter2"));
        var (factory, client, ids) = await StartAsync(provider);
        await using var _ = factory;

        var response = await AskAsync(client, ids.Take(2).Cast<object>());
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Contains("assistantUnavailable", body);
        Assert.DoesNotContain("secret-provider-detail", body);
        Assert.DoesNotContain("hunter2", body);
        Assert.DoesNotContain("InvalidOperationException", body);
        Assert.DoesNotContain("   at ", body);
        Assert.DoesNotContain(factory.Logs, line => line.Contains("secret-provider-detail") || line.Contains("hunter2"));
    }

    // AC-9
    [Fact]
    public async Task Comparison_Assistant_Changes_Nothing_And_Leaves_Neither_The_Question_Nor_The_Answer_Nor_A_Name_In_The_Logs()
    {
        var (factory, client, ids) = await StartAsync();
        await using var _ = factory;
        const string uniqueQuestion = "ZQX-benzersiz-karşılaştırma-sorusu";
        var compareUrl = $"/api/scenarios/compare?ids={string.Join(',', ids)}";
        var listBefore = await (await client.GetAsync("/api/scenarios")).Content.ReadAsStringAsync();
        var compareBefore = await (await client.GetAsync(compareUrl)).Content.ReadAsStringAsync();

        using var answer = await ApiClient.Json(await AskAsync(client, ids.Cast<object>(), uniqueQuestion));
        var answerText = answer.RootElement.GetProperty("text").GetString()!;
        var listAfter = await (await client.GetAsync("/api/scenarios")).Content.ReadAsStringAsync();
        var compareAfter = await (await client.GetAsync(compareUrl)).Content.ReadAsStringAsync();

        Assert.Equal(listBefore, listAfter);
        Assert.Equal(compareBefore, compareAfter);
        Assert.DoesNotContain(factory.Logs, line => line.Contains(uniqueQuestion) || line.Contains(answerText));
        Assert.DoesNotContain(factory.Logs, line => line.Contains("Gizli senaryo adı"));
        // No scenario id in the application's own log lines either (the framework logs the URLs of the two GET calls above, so only Twin.* lines are read).
        var applicationLines = factory.Logs.Where(line => line.StartsWith("Twin.", StringComparison.Ordinal)).ToList();
        Assert.DoesNotContain(applicationLines, line => ids.Any(id => line.Contains(id.ToString(), StringComparison.OrdinalIgnoreCase) || line.Contains(id.ToString("N"), StringComparison.OrdinalIgnoreCase)));
    }

    // VERIFY round 1: a provider citation list with a null element is the fixed no-data answer, never a 500.
    [Fact]
    public async Task Comparison_Assistant_Answers_The_Fixed_No_Data_Answer_And_Not_A_500_When_A_Provider_Citation_Is_Null()
    {
        var provider = new CountingClient(p =>
        {
            var valid = CitesEveryScenario(p, "x").Citations[0];
            return new ComparisonReply("Cevap yok.", [valid, null!]);
        });
        var (factory, client, ids) = await StartAsync(provider);
        await using var _ = factory;

        var response = await AskAsync(client, ids.Take(2).Cast<object>());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var answer = await ApiClient.Json(response);
        Assert.False(answer.RootElement.GetProperty("hasData").GetBoolean());
        Assert.Equal("Bu soruyu yanıtlayacak veri yok.", answer.RootElement.GetProperty("text").GetString());
        Assert.Equal(0, answer.RootElement.GetProperty("references").GetArrayLength());
        Assert.Equal(1, provider.Calls);
    }
}
