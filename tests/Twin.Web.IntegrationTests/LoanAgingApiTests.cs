using System.Net;
using System.Text.Json;

namespace Twin.Web.IntegrationTests;

/// <summary>Spec 0046, CB-5: POST /api/loan/aging.</summary>
[Collection(PostgresCollection.Name)]
[Trait("Category", "Integration")]
public class LoanAgingApiTests(PostgresFixture postgres)
{
    // 12 000 TRY, no interest, 12 months: 1 000 a month, so every expected figure is round and worked out by hand.
    private static object Aging(string principal = "12000", string rate = "0", string period = "monthly", string term = "12", string method = "annuity", string side = "lender", string asOf = "6", string paid = "2500") =>
        new { principalTry = principal, rate, ratePeriod = period, termMonths = term, method, side, asOfMonth = asOf, paidTry = paid };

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

    private static JsonElement Band(JsonElement root, string code) =>
        root.GetProperty("buckets").EnumerateArray().Single(b => b.GetProperty("band").GetString() == code);

    [Fact]
    public async Task A_Valid_Request_Gets_The_Five_Bands_And_The_Totals_With_Money_As_Strings()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.PostAsync("/api/loan/aging", Aging());
        using var doc = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var root = doc.RootElement;
        Assert.Equal("Synthetic", root.GetProperty("source").GetString());
        Assert.Equal("lender", root.GetProperty("side").GetString());
        Assert.Equal("annuity", root.GetProperty("method").GetString());
        Assert.Equal(6, root.GetProperty("asOfMonth").GetInt32());
        Assert.Equal(["current", "days1To30", "days31To60", "days61To90", "over90"], root.GetProperty("buckets").EnumerateArray().Select(b => b.GetProperty("band").GetString()));
        // Paid 2 500 covers months 1 and 2 and half of month 3: 500 is left of month 3 (90 days late), then months 4, 5 and 6.
        Assert.Equal(("0", 0), (Band(root, "over90").GetProperty("overdueTry").GetString(), Band(root, "over90").GetProperty("installmentCount").GetInt32()));
        Assert.Equal(("500", 1), (Band(root, "days61To90").GetProperty("overdueTry").GetString(), Band(root, "days61To90").GetProperty("installmentCount").GetInt32()));
        Assert.Equal("1000", Band(root, "days31To60").GetProperty("overdueTry").GetString());
        Assert.Equal("1000", Band(root, "days1To30").GetProperty("overdueTry").GetString());
        Assert.Equal("1000", Band(root, "current").GetProperty("overdueTry").GetString());
        Assert.Equal(JsonValueKind.String, Band(root, "current").GetProperty("overdueTry").ValueKind);
        var totals = root.GetProperty("totals");
        Assert.Equal("3500", totals.GetProperty("totalOverdueTry").GetString());
        Assert.Equal("6000", totals.GetProperty("notYetDueTry").GetString());
        Assert.Equal("6000", totals.GetProperty("remainingPrincipalTry").GetString());
    }

    [Theory]
    [InlineData("equalPrincipal")]
    [InlineData("bullet")]
    public async Task Every_Method_Is_Accepted_And_Echoed(string method)
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.PostAsync("/api/loan/aging", Aging(method: method, term: "3", asOf: "3", paid: "0"));
        using var doc = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(method, doc.RootElement.GetProperty("method").GetString());
    }

    // The side labels the screen; it never changes a figure.
    [Fact]
    public async Task The_Side_Is_Echoed_And_Changes_No_Figure()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        using var lender = await ApiClient.Json(await client.PostAsync("/api/loan/aging", Aging(side: "lender")));
        using var borrower = await ApiClient.Json(await client.PostAsync("/api/loan/aging", Aging(side: "borrower")));

        Assert.Equal("lender", lender.RootElement.GetProperty("side").GetString());
        Assert.Equal("borrower", borrower.RootElement.GetProperty("side").GetString());
        Assert.Equal(lender.RootElement.GetProperty("buckets").GetRawText(), borrower.RootElement.GetProperty("buckets").GetRawText());
        Assert.Equal(lender.RootElement.GetProperty("totals").GetRawText(), borrower.RootElement.GetProperty("totals").GetRawText());
    }

    // CB-4, CB-5: every error at once, the same shape as the other endpoints (field → Turkish message, field → stable code).
    [Fact]
    public async Task Invalid_Values_Are_Answered_All_At_Once_With_Codes_And_Turkish_Messages()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.PostAsync("/api/loan/aging", Aging(principal: "0", asOf: "-1", paid: "-5"));
        using var doc = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var codes = doc.RootElement.GetProperty("codes");
        foreach (var field in new[] { "principal", "asOfMonth", "paidTry" })
        {
            Assert.Equal("outOfRange", codes.GetProperty(field)[0].GetString());
        }

        var errors = doc.RootElement.GetProperty("errors");
        Assert.Equal("Ay 0 ile vade arasında olmalıdır.", errors.GetProperty("asOfMonth")[0].GetString());
        Assert.Equal("Ödenen tutar 0'dan küçük ya da planın toplam ödemesinden büyük olamaz.", errors.GetProperty("paidTry")[0].GetString());
    }

    [Fact]
    public async Task The_Month_Past_The_Term_And_A_Payment_Past_The_Plan_Are_Refused()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        using var doc = await ApiClient.Json(await client.PostAsync("/api/loan/aging", Aging(asOf: "13", paid: "12000.01")));

        var codes = doc.RootElement.GetProperty("codes");
        Assert.Equal("outOfRange", codes.GetProperty("asOfMonth")[0].GetString());
        Assert.Equal("outOfRange", codes.GetProperty("paidTry")[0].GetString());
    }

    // Spec 0047, CB-1/CB-3: half a cent over the plan's total is accepted, a little more is refused; the error code stays outOfRange.
    [Fact]
    public async Task A_Payment_Up_To_Half_A_Cent_Over_The_Plan_Is_Accepted_And_A_Little_More_Is_Refused()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var accepted = await client.PostAsync("/api/loan/aging", Aging(asOf: "12", paid: "12000.005"));
        using var refused = await ApiClient.Json(await client.PostAsync("/api/loan/aging", Aging(asOf: "12", paid: "12000.005001")));

        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
        Assert.Equal("outOfRange", refused.RootElement.GetProperty("codes").GetProperty("paidTry")[0].GetString());
    }

    // Spec 0047, CB-2: the amount as the screen shows it (to the cent) leaves nothing overdue; from half a cent short it is overdue.
    [Fact]
    public async Task A_Shortfall_Below_Half_A_Cent_Is_Paid_And_Half_A_Cent_Is_Overdue()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        using var paid = await ApiClient.Json(await client.PostAsync("/api/loan/aging", Aging(asOf: "12", paid: "11999.995001")));
        using var short_ = await ApiClient.Json(await client.PostAsync("/api/loan/aging", Aging(asOf: "12", paid: "11999.995")));

        Assert.Equal("0", paid.RootElement.GetProperty("totals").GetProperty("totalOverdueTry").GetString());
        Assert.Equal("0.005", short_.RootElement.GetProperty("totals").GetProperty("totalOverdueTry").GetString());
    }

    [Fact]
    public async Task Too_Many_Decimals_In_The_Payment_Are_Refused()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        using var doc = await ApiClient.Json(await client.PostAsync("/api/loan/aging", Aging(paid: "1.1234567")));

        Assert.Equal("tooManyDecimals", doc.RootElement.GetProperty("codes").GetProperty("paidTry")[0].GetString());
        Assert.Equal("Ödenen tutar en çok 6 ondalık basamak içerebilir.", doc.RootElement.GetProperty("errors").GetProperty("paidTry")[0].GetString());
    }

    // A field that cannot be read does not hide the others, and a plan field that failed does not make the month or the payment wrong against a plan that was never read.
    [Fact]
    public async Task A_Field_That_Cannot_Be_Read_Does_Not_Hide_Or_Invent_Other_Errors()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.PostAsync("/api/loan/aging", Aging(term: "abc", asOf: "8", paid: "5000", principal: "12.5.1"));
        using var doc = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var codes = doc.RootElement.GetProperty("codes");
        Assert.Equal("notANumber", codes.GetProperty("term")[0].GetString());
        Assert.Equal("notANumber", codes.GetProperty("principal")[0].GetString());
        Assert.False(codes.TryGetProperty("asOfMonth", out var month), "the month was read and the term was not: it must not be judged against a placeholder: " + month);
        Assert.False(codes.TryGetProperty("paidTry", out var paid), "the payment was read and the plan was not: it must not be judged against a placeholder: " + paid);
    }

    [Fact]
    public async Task A_Fractional_Month_Is_Not_An_Integer()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        using var doc = await ApiClient.Json(await client.PostAsync("/api/loan/aging", Aging(asOf: "3.5")));

        Assert.Equal("notAnInteger", doc.RootElement.GetProperty("codes").GetProperty("asOfMonth")[0].GetString());
        Assert.Equal("Ay tam sayı olmalıdır.", doc.RootElement.GetProperty("errors").GetProperty("asOfMonth")[0].GetString());
    }

    [Fact]
    public async Task A_Body_Without_Fields_Is_Answered_With_The_Required_Errors()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.PostAsync("/api/loan/aging", new { });
        using var doc = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var codes = doc.RootElement.GetProperty("codes");
        foreach (var field in new[] { "principal", "rate", "ratePeriod", "term", "method", "side", "asOfMonth", "paidTry" })
        {
            Assert.Equal("required", codes.GetProperty(field)[0].GetString());
        }
    }

    [Fact]
    public async Task A_Result_That_Does_Not_Fit_Is_Refused_Not_A_500()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.PostAsync("/api/loan/aging", Aging(principal: "1000000000000", rate: "1", term: "360", asOf: "10", paid: "0"));
        using var doc = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("resultTooLarge", doc.RootElement.GetProperty("codes").GetProperty("result")[0].GetString());
    }

    [Fact]
    public async Task Without_A_Session_The_Endpoint_Is_Unauthorized()
    {
        var (factory, client) = await StartAsync(signedIn: false);
        await using var _ = factory;

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync("/api/loan/aging", Aging())).StatusCode);
    }

    [Fact]
    public async Task Without_An_Antiforgery_Token_The_Request_Is_Rejected()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync("/api/loan/aging", Aging(), withCsrf: false)).StatusCode);
    }
}
