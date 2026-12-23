using System.Net;
using System.Text.Json;

namespace Twin.Web.IntegrationTests;

/// <summary>
/// Spec 0058: the optional <c>interestKind</c> of the loan endpoints. 12 000 TRY at 2 % a month over 12 months: simple interest is 240 a month, a round plan
/// (1 240 an instalment, 2 880 interest in all) worked out by hand and with Python Decimal.
/// </summary>
[Collection(PostgresCollection.Name)]
[Trait("Category", "Integration")]
public class LoanSimpleApiTests(PostgresFixture postgres)
{
    private static Dictionary<string, object?> Loan(string? interestKind = null, string principal = "12000") =>
        new Dictionary<string, object?>
        {
            ["principalTry"] = principal,
            ["rate"] = "0.02",
            ["ratePeriod"] = "monthly",
            ["termMonths"] = "12",
            ["method"] = "annuity",
            ["side"] = "lender",
            ["interestKind"] = interestKind,
        }.Where(p => p.Value is not null).ToDictionary(p => p.Key, p => p.Value);

    private static Dictionary<string, object?> With(Dictionary<string, object?> body, params (string Key, object Value)[] extra)
    {
        foreach (var (key, value) in extra)
        {
            body[key] = value;
        }

        return body;
    }

    private async Task<(TwinFactory Factory, ApiClient Client)> StartAsync()
    {
        var factory = new TwinFactory(await postgres.CreateDatabaseAsync());
        var client = new ApiClient(factory.CreateClient());
        Assert.Equal(HttpStatusCode.OK, (await client.LoginAsync()).StatusCode);
        return (factory, client);
    }

    private static string[] Names(JsonElement element) => element.EnumerateObject().Select(p => p.Name).ToArray();

    private static async Task<JsonElement> Codes(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var doc = await ApiClient.Json(response);
        return doc.RootElement.GetProperty("codes").Clone();
    }

    // CB-1/PB-1: no kind and "compound" give the very same response text, and it is the response the schedule always gave.
    [Fact]
    public async Task Without_A_Kind_And_With_Compound_The_Response_Is_Identical()
    {
        var (factory, client) = await StartAsync();
        await using var app = factory;

        var plain = await (await client.PostAsync("/api/loan/schedule", Loan())).Content.ReadAsStringAsync();
        var compound = await (await client.PostAsync("/api/loan/schedule", Loan("compound"))).Content.ReadAsStringAsync();

        Assert.Equal(plain, compound);
        using var doc = JsonDocument.Parse(plain);
        Assert.Equal(["source", "side", "method", "monthlyRate", "rows", "totals", "effectiveAnnualRate", "yearly"], Names(doc.RootElement));
        Assert.DoesNotContain("interestKind", plain, StringComparison.Ordinal);
    }

    // CB-4: simple interest gives the flat plan, says so, and leaves out the effective yearly rate (it is defined for compounding).
    [Fact]
    public async Task Simple_Schedule_Is_The_Flat_Plan_Without_An_Effective_Rate()
    {
        var (factory, client) = await StartAsync();
        await using var app = factory;

        using var doc = await ApiClient.Json(await client.PostAsync("/api/loan/schedule", Loan("simple")));

        var root = doc.RootElement;
        Assert.Equal("simple", root.GetProperty("interestKind").GetString());
        Assert.False(root.TryGetProperty("effectiveAnnualRate", out _));
        var first = root.GetProperty("rows")[0];
        Assert.Equal("1240", first.GetProperty("installmentTry").GetString());
        Assert.Equal("240", first.GetProperty("interestTry").GetString());
        Assert.Equal("1000", first.GetProperty("principalTry").GetString());
        Assert.Equal("11000", first.GetProperty("remainingTry").GetString());
        Assert.Equal("2880", root.GetProperty("totals").GetProperty("totalInterestTry").GetString());
        Assert.Equal("14880", root.GetProperty("totals").GetProperty("totalPaymentTry").GetString());
        Assert.Equal(1, root.GetProperty("yearly").GetArrayLength());
    }

    // CB-4: a kind that is neither is refused on its own field, together with the other errors of the request.
    [Fact]
    public async Task An_Unknown_Kind_Is_Refused_With_The_Other_Errors()
    {
        var (factory, client) = await StartAsync();
        await using var app = factory;

        var codes = await Codes(await client.PostAsync("/api/loan/schedule", Loan("weekly", principal: "0")));

        Assert.Equal("invalidInterestKind", codes.GetProperty("interestKind")[0].GetString());
        Assert.Equal("outOfRange", codes.GetProperty("principal")[0].GetString());
    }

    // CB-5: the aging of a simple plan: nothing paid, month 3, three instalments of 1 240 aged 60, 30 and 0 days.
    [Fact]
    public async Task Aging_Reads_The_Simple_Plan()
    {
        var (factory, client) = await StartAsync();
        await using var app = factory;

        using var doc = await ApiClient.Json(await client.PostAsync("/api/loan/aging", With(Loan("simple"), ("asOfMonth", "3"), ("paidTry", "0"))));

        var root = doc.RootElement;
        var bucket = root.GetProperty("buckets").EnumerateArray().Single(b => b.GetProperty("band").GetString() == "days31To60");
        Assert.Equal("1240", bucket.GetProperty("overdueTry").GetString());
        Assert.Equal("3720", root.GetProperty("totals").GetProperty("totalOverdueTry").GetString());
    }

    // CB-6: an extra payment on a simple-interest loan is refused, not computed with the compound rule; the compound one still works.
    [Fact]
    public async Task Prepayment_Is_Refused_For_Simple_Interest_And_Works_For_Compound()
    {
        var (factory, client) = await StartAsync();
        await using var app = factory;

        var extra = (("extraMonth", (object)"3"), ("extraTry", (object)"1000"), ("effect", (object)"lowerInstallment"));
        var simple = await Codes(await client.PostAsync("/api/loan/prepayment", With(Loan("simple"), extra.Item1, extra.Item2, extra.Item3)));
        Assert.Equal("unsupportedInterestKind", simple.GetProperty("interestKind")[0].GetString());

        var compound = await client.PostAsync("/api/loan/prepayment", With(Loan("compound"), extra.Item1, extra.Item2, extra.Item3));
        Assert.Equal(HttpStatusCode.OK, compound.StatusCode);
    }
}
