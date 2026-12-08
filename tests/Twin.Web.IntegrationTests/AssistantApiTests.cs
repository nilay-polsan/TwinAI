using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Twin.Application;
using Twin.Domain;

namespace Twin.Web.IntegrationTests;

/// <summary>
/// Spec 0009: the assistant endpoint on the real application and a real PostgreSQL database. The shipped provider is the offline
/// fake; where a test needs a provider that fails or counts its calls, it swaps in a scripted one.
/// </summary>
[Collection(PostgresCollection.Name)]
[Trait("Category", "Integration")]
public class AssistantApiTests(PostgresFixture postgres)
{
    private const string Question = "Üçüncü yıl fon büyüklüğü ne?";

    private sealed class CountingClient(Func<AssistantPrompt, AssistantReply>? reply = null, Exception? fail = null) : IAssistantClient
    {
        public string Name => "counting";

        public int Calls { get; private set; }

        public Task<AssistantReply> AskAsync(AssistantPrompt prompt, CancellationToken cancellationToken)
        {
            Calls++;
            return fail is not null ? throw fail : Task.FromResult(reply!(prompt));
        }
    }

    private async Task<(TwinFactory Factory, ApiClient Client, Guid SyntheticId)> StartAsync(IAssistantClient? provider = null, bool signedIn = true)
    {
        var factory = new TwinFactory(
            await postgres.CreateDatabaseAsync(),
            configureServices: provider is null ? null : services => services.AddSingleton(provider));
        var client = new ApiClient(factory.CreateClient());
        if (signedIn)
        {
            Assert.Equal(HttpStatusCode.OK, (await client.LoginAsync()).StatusCode);
        }

        var saved = await client.PostAsync("/api/scenarios", new
        {
            name = "Gizli senaryo adı",
            input = new { initialFundTry = "100000000", memberCount = "50000", monthlyDuesTry = "200", duesIncreaseRate = "0.20" },
        });
        if (signedIn)
        {
            Assert.Equal(HttpStatusCode.Created, saved.StatusCode);
            using var doc = await ApiClient.Json(saved);
            return (factory, client, doc.RootElement.GetProperty("id").GetGuid());
        }

        return (factory, client, Guid.NewGuid());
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

    private static Task<HttpResponseMessage> AskAsync(ApiClient client, Guid id, string? question = Question) =>
        client.PostAsync($"/api/scenarios/{id}/assistant", new { question });

    // AC-1, AC-12 (provider name)
    [Fact]
    public async Task Assistant_Answers_With_Figures_From_The_Stored_Scenario_Labelled_Synthetic_And_Fake()
    {
        var (factory, client, id) = await StartAsync();
        await using var _ = factory;

        var response = await AskAsync(client, id);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var answer = await ApiClient.Json(response);
        using var scenario = await ApiClient.Json(await client.GetAsync($"/api/scenarios/{id}"));
        var last = scenario.RootElement.GetProperty("points").EnumerateArray().MaxBy(p => p.GetProperty("years").GetInt32());
        var reference = Assert.Single(answer.RootElement.GetProperty("references").EnumerateArray());

        Assert.True(answer.RootElement.GetProperty("hasData").GetBoolean());
        Assert.Equal("Synthetic", answer.RootElement.GetProperty("source").GetString());
        Assert.Equal("fake", answer.RootElement.GetProperty("provider").GetString());
        Assert.Equal(last.GetProperty("years").GetInt32(), reference.GetProperty("years").GetInt32());
        Assert.Equal("scenario", reference.GetProperty("figure").GetString());
        Assert.Equal(last.GetProperty("scenarioFundSizeTry").GetString(), reference.GetProperty("valueTry").GetString());
        Assert.Contains("TRY", answer.RootElement.GetProperty("text").GetString());
    }

    // AC-2 end to end: a provider text with a number the scenario does not hold never reaches the user.
    [Fact]
    public async Task Assistant_Replaces_A_Provider_Text_With_A_Foreign_Number_By_The_Fixed_No_Data_Answer()
    {
        var provider = new CountingClient(p => new AssistantReply(
            "Fon 777.777.777 TRY olacak.", [new AssistantCitation(3, AssistantFigure.Scenario, p.Facts.Points.Single(x => x.Years == 3).ScenarioFundSizeTry)]));
        var (factory, client, id) = await StartAsync(provider);
        await using var _ = factory;

        using var answer = await ApiClient.Json(await AskAsync(client, id));

        Assert.False(answer.RootElement.GetProperty("hasData").GetBoolean());
        Assert.Equal("Bu soruyu yanıtlayacak veri yok.", answer.RootElement.GetProperty("text").GetString());
        Assert.Equal(0, answer.RootElement.GetProperty("references").GetArrayLength());
        Assert.DoesNotContain("777", answer.RootElement.GetRawText());
    }

    // AC-7
    [Fact]
    public async Task Assistant_Refuses_A_Real_Scenario_With_409_And_Never_Calls_The_Provider()
    {
        var provider = new CountingClient(_ => new AssistantReply("x", []));
        var (factory, client, syntheticId) = await StartAsync(provider);
        await using var _ = factory;
        var realId = await AddRealScenarioAsync(factory, syntheticId);

        var response = await AskAsync(client, realId);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        using var problem = await ApiClient.Json(response);
        Assert.Equal("assistantRealData", problem.RootElement.GetProperty("code").GetString());
        Assert.Equal(0, provider.Calls);
    }

    // AC-9
    [Theory]
    [InlineData(null, "required")]
    [InlineData("", "required")]
    [InlineData("   ", "required")]
    public async Task Assistant_Rejects_An_Empty_Question_With_The_Right_Field_And_Code(string? question, string code)
    {
        var (factory, client, id) = await StartAsync();
        await using var _ = factory;

        var response = await AskAsync(client, id, question);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var problem = await ApiClient.Json(response);
        Assert.Equal(code, problem.RootElement.GetProperty("codes").GetProperty("question")[0].GetString());
        Assert.Equal("Soru boş bırakılamaz.", problem.RootElement.GetProperty("errors").GetProperty("question")[0].GetString());
    }

    [Fact]
    public async Task Assistant_Accepts_500_Characters_And_Rejects_501()
    {
        var (factory, client, id) = await StartAsync();
        await using var _ = factory;

        var ok = await AskAsync(client, id, new string('a', 500));
        var tooLong = await AskAsync(client, id, new string('a', 501));

        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
        using var problem = await ApiClient.Json(tooLong);
        Assert.Equal("questionTooLong", problem.RootElement.GetProperty("codes").GetProperty("question")[0].GetString());
    }

    // AC-10
    [Fact]
    public async Task Assistant_Answers_404_For_An_Unknown_Scenario_401_Without_Login_And_400_Without_The_Csrf_Token()
    {
        var (factory, client, id) = await StartAsync();
        await using var _ = factory;
        var anonymous = new ApiClient(factory.CreateClient());

        Assert.Equal(HttpStatusCode.NotFound, (await AskAsync(client, Guid.NewGuid())).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PostAsync($"/api/scenarios/{id}/assistant", new { question = Question })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync($"/api/scenarios/{id}/assistant", new { question = Question }, withCsrf: false)).StatusCode);
    }

    // AC-11
    [Fact]
    public async Task Assistant_Answers_503_Without_Internal_Detail_When_The_Provider_Fails()
    {
        var provider = new CountingClient(fail: new InvalidOperationException("secret-provider-detail Host=db.internal Password=hunter2"));
        var (factory, client, id) = await StartAsync(provider);
        await using var _ = factory;

        var response = await AskAsync(client, id);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Contains("assistantUnavailable", body);
        Assert.DoesNotContain("secret-provider-detail", body);
        Assert.DoesNotContain("hunter2", body);
        Assert.DoesNotContain("InvalidOperationException", body);
        Assert.DoesNotContain("   at ", body);
        Assert.DoesNotContain(factory.Logs, line => line.Contains("secret-provider-detail") || line.Contains("hunter2"));
    }

    // AC-12
    [Fact]
    public async Task Assistant_Changes_Nothing_And_Leaves_Neither_The_Question_Nor_The_Answer_In_The_Logs()
    {
        var (factory, client, id) = await StartAsync();
        await using var _ = factory;
        const string uniqueQuestion = "ZQX-benzersiz-soru-metni";
        using var before = await ApiClient.Json(await client.GetAsync("/api/scenarios"));
        var openedBefore = await (await client.GetAsync($"/api/scenarios/{id}")).Content.ReadAsStringAsync();

        using var answer = await ApiClient.Json(await AskAsync(client, id, uniqueQuestion));
        var answerText = answer.RootElement.GetProperty("text").GetString()!;
        using var after = await ApiClient.Json(await client.GetAsync("/api/scenarios"));
        var openedAfter = await (await client.GetAsync($"/api/scenarios/{id}")).Content.ReadAsStringAsync();

        Assert.Equal(before.RootElement.GetRawText(), after.RootElement.GetRawText());
        Assert.Equal(openedBefore, openedAfter);
        Assert.DoesNotContain(factory.Logs, line => line.Contains(uniqueQuestion) || line.Contains(answerText));
        Assert.DoesNotContain(factory.Logs, line => line.Contains("Gizli senaryo adı"));
    }

    // AC-8 end to end: what the provider gets carries no scenario name and no user.
    [Fact]
    public async Task Assistant_Sends_The_Provider_No_Scenario_Name_Id_Or_User()
    {
        AssistantPrompt? seen = null;
        var provider = new CountingClient(p =>
        {
            seen = p;
            return new AssistantReply("Cevap yok.", []);
        });
        var (factory, client, id) = await StartAsync(provider);
        await using var _ = factory;

        await AskAsync(client, id, "Soru bu");

        Assert.NotNull(seen);
        var sent = JsonSerializer.Serialize(seen);
        Assert.DoesNotContain("Gizli senaryo adı", sent);
        Assert.DoesNotContain(id.ToString(), sent);
        Assert.DoesNotContain("admin", sent);
        Assert.Equal(3, seen!.Facts.Points.Count);
    }
}
