using System.Globalization;
using System.Net;
using System.Text.Json;

namespace Twin.Web.IntegrationTests;

[Collection(PostgresCollection.Name)]
[Trait("Category", "Integration")]
public class ComparisonApiTests(PostgresFixture postgres)
{
    private static object Input(string fund, string members, string dues, string rate) =>
        new { initialFundTry = fund, memberCount = members, monthlyDuesTry = dues, duesIncreaseRate = rate };

    private async Task<(TwinFactory Factory, ApiClient Client)> StartAsync(bool signedIn = true)
    {
        var factory = new TwinFactory(await postgres.CreateDatabaseAsync());
        var client = new ApiClient(factory.CreateClient());
        if (signedIn)
        {
            Assert.Equal(HttpStatusCode.OK, (await client.LoginAsync()).StatusCode);
        }

        return (factory, client);
    }

    private static async Task<Guid> SaveAsync(ApiClient client, string name, object input)
    {
        var response = await client.PostAsync("/api/scenarios", new { name, input });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var doc = await ApiClient.Json(response);
        return doc.RootElement.GetProperty("id").GetGuid();
    }

    // The spec's A (reference case), B (10 %) and C (0 %).
    private static async Task<Guid[]> SaveAbcAsync(ApiClient client) =>
    [
        await SaveAsync(client, "A", Input("100000000", "50000", "200", "0.20")),
        await SaveAsync(client, "B", Input("100000000", "50000", "200", "0.10")),
        await SaveAsync(client, "C", Input("100000000", "50000", "200", "0")),
    ];

    private static string Url(IEnumerable<Guid> ids, Guid? reference = null) =>
        "/api/scenarios/compare?ids=" + string.Join(',', ids) + (reference is null ? "" : "&reference=" + reference);

    private static decimal D(JsonElement e) => decimal.Parse(e.GetString()!, CultureInfo.InvariantCulture);

    private static decimal[] Diffs(JsonElement scenario) =>
        scenario.GetProperty("differenceToReference").EnumerateArray().Select(p => D(p.GetProperty("differenceTry"))).ToArray();

    private static decimal[] Funds(JsonElement scenario) =>
        scenario.GetProperty("scenario").GetProperty("points").EnumerateArray().Select(p => D(p.GetProperty("scenarioFundSizeTry"))).ToArray();

    [Fact]
    public async Task Compare_Without_A_Session_Returns_401_And_No_Data()
    {
        var (factory, client) = await StartAsync(signedIn: false);
        await using var _ = factory;

        var response = await client.GetAsync(Url([Guid.NewGuid(), Guid.NewGuid()]));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("scenario", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Compare_Reference_Case_Of_Three_Scenarios_Matches_Hand_Computed_Differences()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;
        var ids = await SaveAbcAsync(client);

        var response = await client.GetAsync(Url(ids));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var doc = await ApiClient.Json(response);
        var scenarios = doc.RootElement.GetProperty("scenarios").EnumerateArray().ToArray();
        Assert.Equal(ids[0], doc.RootElement.GetProperty("referenceId").GetGuid());
        Assert.Equal(["A", "B", "C"], scenarios.Select(s => s.GetProperty("scenario").GetProperty("name").GetString()!).ToArray());
        Assert.Equal([244_000_000m, 532_000_000m, 820_000_000m], Funds(scenarios[0]));
        Assert.Equal([232_000_000m, 496_000_000m, 760_000_000m], Funds(scenarios[1]));
        Assert.Equal([220_000_000m, 460_000_000m, 700_000_000m], Funds(scenarios[2]));
        Assert.Equal(JsonValueKind.Null, scenarios[0].GetProperty("differenceToReference").ValueKind);
        Assert.Equal([-12_000_000m, -36_000_000m, -60_000_000m], Diffs(scenarios[1]));
        Assert.Equal([-24_000_000m, -72_000_000m, -120_000_000m], Diffs(scenarios[2]));
    }

    [Fact]
    public async Task Compare_With_Another_Reference_Matches_Hand_Computed_Differences()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;
        var ids = await SaveAbcAsync(client);

        var response = await client.GetAsync(Url(ids, ids[1]));

        using var doc = await ApiClient.Json(response);
        var scenarios = doc.RootElement.GetProperty("scenarios").EnumerateArray().ToArray();
        Assert.Equal(ids[1], doc.RootElement.GetProperty("referenceId").GetGuid());
        Assert.Equal([12_000_000m, 36_000_000m, 60_000_000m], Diffs(scenarios[0]));
        Assert.Equal(JsonValueKind.Null, scenarios[1].GetProperty("differenceToReference").ValueKind);
        Assert.Equal([-12_000_000m, -36_000_000m, -60_000_000m], Diffs(scenarios[2]));
    }

    [Fact]
    public async Task Compare_Keeps_Kurus_Precision()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;
        var low = await SaveAsync(client, "Düşük", Input("0", "3", "0.10", "0"));
        var high = await SaveAsync(client, "Yüksek", Input("0", "3", "0.30", "0"));

        using var doc = await ApiClient.Json(await client.GetAsync(Url([low, high])));

        var scenarios = doc.RootElement.GetProperty("scenarios").EnumerateArray().ToArray();
        Assert.Equal("3.6", scenarios[0].GetProperty("scenario").GetProperty("points")[0].GetProperty("scenarioFundSizeTry").GetString());
        Assert.Equal("10.8", scenarios[1].GetProperty("scenario").GetProperty("points")[0].GetProperty("scenarioFundSizeTry").GetString());
        Assert.Equal("7.2", scenarios[1].GetProperty("differenceToReference")[0].GetProperty("differenceTry").GetString());
    }

    [Fact]
    public async Task Compare_Largest_Allowed_Inputs_Keep_Every_Digit()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;
        var big = await SaveAsync(client, "En büyük", Input("1000000000000", "10000000", "1000000000000", "2"));
        var small = await SaveAsync(client, "Küçük", Input("0.01", "1", "0.01", "0"));

        var response = await client.GetAsync(Url([big, small]));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var doc = await ApiClient.Json(response);
        var scenarios = doc.RootElement.GetProperty("scenarios").EnumerateArray().ToArray();
        var bigFunds = Funds(scenarios[0]);
        var smallFunds = Funds(scenarios[1]);
        Assert.True(bigFunds[2] > 1_000_000_000_000_000_000m);
        Assert.Equal(smallFunds.Zip(bigFunds, (s, b) => s - b).ToArray(), Diffs(scenarios[1]));

        // The text is the full decimal: no exponent, no rounding.
        var text = scenarios[1].GetProperty("differenceToReference")[2].GetProperty("differenceTry").GetString()!;
        Assert.DoesNotContain('E', text);
        Assert.Equal(smallFunds[2] - bigFunds[2], decimal.Parse(text, CultureInfo.InvariantCulture));
    }

    [Fact]
    public async Task Compare_Two_Scenarios_Saved_On_The_Largest_Allowed_Inputs_Keep_Every_Digit()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;
        var top = await SaveAsync(client, "En büyük 200", Input("1000000000000", "10000000", "1000000000000", "2"));
        var almost = await SaveAsync(client, "En büyük 199", Input("1000000000000", "10000000", "1000000000000", "1.99"));

        var response = await client.GetAsync(Url([top, almost]));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var doc = await ApiClient.Json(response);
        var scenarios = doc.RootElement.GetProperty("scenarios").EnumerateArray().ToArray();
        var topFunds = Funds(scenarios[0]);
        var almostFunds = Funds(scenarios[1]);
        Assert.True(topFunds[2] > 1_000_000_000_000_000_000m);
        Assert.Equal(almostFunds.Zip(topFunds, (a, t) => a - t).ToArray(), Diffs(scenarios[1]));
        Assert.All(Diffs(scenarios[1]), d => Assert.True(d < 0m));
    }

    [Fact]
    public async Task Compare_Carries_Source_Label_Per_Scenario()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;
        var ids = await SaveAbcAsync(client);

        using var doc = await ApiClient.Json(await client.GetAsync(Url(ids)));

        Assert.All(
            doc.RootElement.GetProperty("scenarios").EnumerateArray(),
            s => Assert.Equal("Synthetic", s.GetProperty("scenario").GetProperty("source").GetString()));
    }

    [Fact]
    public async Task Compare_Leaves_Saved_Scenarios_Unchanged()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;
        var ids = await SaveAbcAsync(client);
        var listBefore = await (await client.GetAsync("/api/scenarios")).Content.ReadAsStringAsync();
        var openBefore = await (await client.GetAsync($"/api/scenarios/{ids[1]}")).Content.ReadAsStringAsync();

        await client.GetAsync(Url(ids, ids[2]));
        await client.GetAsync(Url([ids[0]]));

        Assert.Equal(listBefore, await (await client.GetAsync("/api/scenarios")).Content.ReadAsStringAsync());
        Assert.Equal(openBefore, await (await client.GetAsync($"/api/scenarios/{ids[1]}")).Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Compare_Same_Selection_Twice_Gives_Identical_Answers()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;
        var ids = await SaveAbcAsync(client);

        var first = await (await client.GetAsync(Url(ids, ids[1]))).Content.ReadAsStringAsync();
        var second = await (await client.GetAsync(Url(ids, ids[1]))).Content.ReadAsStringAsync();

        Assert.Equal(first, second);
    }

    [Fact]
    public async Task Compare_Rejects_Invalid_Selections_With_Turkish_Messages()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;
        var ids = await SaveAbcAsync(client);
        var six = new[] { ids[0], ids[1], ids[2], Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid() };
        var cases = new (string Url, string Field, string Code, string Message)[]
        {
            (Url([ids[0]]), "ids", "comparisonTooFew", "Karşılaştırmak için en az 2 senaryo seçin."),
            ("/api/scenarios/compare", "ids", "comparisonTooFew", "Karşılaştırmak için en az 2 senaryo seçin."),
            (Url(six), "ids", "comparisonTooMany", "En çok 5 senaryo karşılaştırılabilir."),
            (Url([ids[0], ids[1], ids[0]]), "ids", "comparisonDuplicate", "Aynı senaryo bir kereden fazla seçilemez."),
            (Url([ids[0], Guid.NewGuid()]), "ids", "notFound", "Senaryo bulunamadı."),
            (Url([ids[0], ids[1]], ids[2]), "reference", "referenceNotSelected", "Referans senaryo seçilen senaryolardan biri olmalıdır."),
            ($"/api/scenarios/compare?ids={ids[0]},not-a-guid", "ids", "comparisonInvalidId", "Senaryo kimliği geçersiz."),
        };

        foreach (var c in cases)
        {
            var response = await client.GetAsync(c.Url);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            using var doc = await ApiClient.Json(response);
            Assert.Equal(c.Message, doc.RootElement.GetProperty("errors").GetProperty(c.Field)[0].GetString());
            Assert.Equal(c.Code, doc.RootElement.GetProperty("codes").GetProperty(c.Field)[0].GetString());
            Assert.False(doc.RootElement.TryGetProperty("scenarios", out var partial), $"no partial result: {partial}");
        }
    }
}
