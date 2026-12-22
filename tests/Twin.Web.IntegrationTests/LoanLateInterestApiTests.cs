using System.Net;
using System.Text.Json;

namespace Twin.Web.IntegrationTests;

/// <summary>Spec 0052, CB-5: the optional late-interest fields of POST /api/loan/aging.</summary>
[Collection(PostgresCollection.Name)]
[Trait("Category", "Integration")]
public class LoanLateInterestApiTests(PostgresFixture postgres)
{
    // 12 000 TRY, no interest, 12 months: 1 000 a month (as in LoanAgingApiTests). Nothing paid at month 6, 3 % a month late = 450 in all (worked out by hand and in Python).
    private static Dictionary<string, string> Aging(string asOf = "6", string paid = "0", string? lateRate = null, string? latePeriod = null)
    {
        var body = new Dictionary<string, string>
        {
            ["principalTry"] = "12000",
            ["rate"] = "0",
            ["ratePeriod"] = "monthly",
            ["termMonths"] = "12",
            ["method"] = "annuity",
            ["side"] = "lender",
            ["asOfMonth"] = asOf,
            ["paidTry"] = paid,
        };
        if (lateRate is not null)
        {
            body["lateRate"] = lateRate;
        }

        if (latePeriod is not null)
        {
            body["lateRatePeriod"] = latePeriod;
        }

        return body;
    }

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

    private static string[] Names(JsonElement element) => element.EnumerateObject().Select(p => p.Name).ToArray();

    // CB-1, CB-5: without a late rate the answer is the one it always was: the same members, no late-interest member (absent, not null).
    [Fact]
    public async Task Without_A_Late_Rate_The_Answer_Has_No_Late_Interest_Member_At_All()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.PostAsync("/api/loan/aging", Aging());
        var raw = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(raw);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.DoesNotContain("late", raw, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(["source", "side", "method", "asOfMonth", "buckets", "totals"], Names(doc.RootElement));
        Assert.All(doc.RootElement.GetProperty("buckets").EnumerateArray(), b => Assert.Equal(["band", "overdueTry", "installmentCount"], Names(b)));
        Assert.Equal(["totalOverdueTry", "notYetDueTry", "remainingPrincipalTry"], Names(doc.RootElement.GetProperty("totals")));
    }

    // Blank late fields are the same as none (a screen that clears the field sends nothing, a client may send an empty string).
    [Fact]
    public async Task Blank_Late_Fields_Count_As_No_Late_Rate()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.PostAsync("/api/loan/aging", Aging(lateRate: "  ", latePeriod: ""));
        var raw = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.DoesNotContain("late", raw, StringComparison.OrdinalIgnoreCase);
    }

    // CB-2, CB-3, CB-5: 3 % a month: 30 / 60 / 90 / 270, total 450, due 6 000 + 450; money is a string.
    [Fact]
    public async Task A_Late_Rate_Adds_The_Interest_To_Every_Band_And_The_Totals_As_Strings()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.PostAsync("/api/loan/aging", Aging(lateRate: "0.03", latePeriod: "monthly"));
        using var doc = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var root = doc.RootElement;
        Assert.Equal("0", Band(root, "current").GetProperty("lateInterestTry").GetString());
        Assert.Equal("30", Band(root, "days1To30").GetProperty("lateInterestTry").GetString());
        Assert.Equal("60", Band(root, "days31To60").GetProperty("lateInterestTry").GetString());
        Assert.Equal("90", Band(root, "days61To90").GetProperty("lateInterestTry").GetString());
        Assert.Equal("270", Band(root, "over90").GetProperty("lateInterestTry").GetString());
        Assert.Equal(JsonValueKind.String, Band(root, "over90").GetProperty("lateInterestTry").ValueKind);
        var totals = root.GetProperty("totals");
        Assert.Equal("450", totals.GetProperty("totalLateInterestTry").GetString());
        Assert.Equal("6450", totals.GetProperty("totalDueWithLateInterestTry").GetString());
        // The figures that were there are untouched.
        Assert.Equal("6000", totals.GetProperty("totalOverdueTry").GetString());
        Assert.Equal("1000", Band(root, "days1To30").GetProperty("overdueTry").GetString());
    }

    [Fact]
    public async Task A_Yearly_Late_Rate_Is_A_Twelfth_A_Month()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        using var yearly = await ApiClient.Json(await client.PostAsync("/api/loan/aging", Aging(lateRate: "0.36", latePeriod: "annual")));
        using var monthly = await ApiClient.Json(await client.PostAsync("/api/loan/aging", Aging(lateRate: "0.03", latePeriod: "monthly")));

        Assert.Equal(monthly.RootElement.GetProperty("totals").GetRawText(), yearly.RootElement.GetProperty("totals").GetRawText());
    }

    // Partly paid: 2 500 paid, so 135 in all (45 + 60 + 30), worked out by hand.
    [Fact]
    public async Task Only_What_Is_Unpaid_Runs_Up_Interest()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        using var doc = await ApiClient.Json(await client.PostAsync("/api/loan/aging", Aging(paid: "2500", lateRate: "0.03", latePeriod: "monthly")));

        var totals = doc.RootElement.GetProperty("totals");
        Assert.Equal("135", totals.GetProperty("totalLateInterestTry").GetString());
        Assert.Equal("3635", totals.GetProperty("totalDueWithLateInterestTry").GetString());
        Assert.Equal("45", Band(doc.RootElement, "days61To90").GetProperty("lateInterestTry").GetString());
    }

    // A zero rate is valid: the members are there and zero.
    [Fact]
    public async Task A_Zero_Late_Rate_Gives_Zero_Members_Not_Absent_Ones()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        using var doc = await ApiClient.Json(await client.PostAsync("/api/loan/aging", Aging(lateRate: "0", latePeriod: "monthly")));

        Assert.Equal("0", doc.RootElement.GetProperty("totals").GetProperty("totalLateInterestTry").GetString());
        Assert.Equal("6000", doc.RootElement.GetProperty("totals").GetProperty("totalDueWithLateInterestTry").GetString());
    }

    // CB-4: both or neither. The error is on the field that is missing.
    [Theory]
    [InlineData("0.03", null, "lateRatePeriod")]
    [InlineData(null, "monthly", "lateRate")]
    public async Task One_Late_Field_Without_The_Other_Is_Refused_On_The_Missing_One(string? rate, string? period, string missing)
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.PostAsync("/api/loan/aging", Aging(lateRate: rate, latePeriod: period));
        using var doc = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("incompleteLateRate", doc.RootElement.GetProperty("codes").GetProperty(missing)[0].GetString());
        Assert.Equal("Gecikme faizi için oran ve dönem birlikte girilmelidir.", doc.RootElement.GetProperty("errors").GetProperty(missing)[0].GetString());
    }

    [Theory]
    [InlineData("1.5", "monthly", "lateRate", "outOfRange", "Gecikme faizi oranı %0 ile %100 arasında olmalıdır.")]
    [InlineData("-0.1", "monthly", "lateRate", "outOfRange", "Gecikme faizi oranı %0 ile %100 arasında olmalıdır.")]
    [InlineData("0.1234567", "monthly", "lateRate", "tooManyDecimals", "Gecikme faizi oranı en çok 6 ondalık basamak içerebilir.")]
    [InlineData("abc", "monthly", "lateRate", "notANumber", "Geçerli bir sayı girin.")]
    [InlineData("0.03", "weekly", "lateRatePeriod", "outOfRange", "Gecikme faizi dönemi aylık ya da yıllık olmalıdır.")]
    public async Task An_Invalid_Late_Rate_Is_Refused_With_A_Code_And_A_Turkish_Message(string rate, string period, string field, string code, string message)
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.PostAsync("/api/loan/aging", Aging(lateRate: rate, latePeriod: period));
        using var doc = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(code, doc.RootElement.GetProperty("codes").GetProperty(field)[0].GetString());
        Assert.Equal(message, doc.RootElement.GetProperty("errors").GetProperty(field)[0].GetString());
    }

    // All errors at once: a bad late rate is reported next to a bad month and a bad payment.
    [Fact]
    public async Task A_Bad_Late_Rate_Is_Reported_Together_With_The_Other_Errors()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        using var doc = await ApiClient.Json(await client.PostAsync("/api/loan/aging", Aging(asOf: "-1", paid: "-5", lateRate: "2", latePeriod: "monthly")));

        var codes = doc.RootElement.GetProperty("codes");
        Assert.Equal("outOfRange", codes.GetProperty("asOfMonth")[0].GetString());
        Assert.Equal("outOfRange", codes.GetProperty("paidTry")[0].GetString());
        Assert.Equal("outOfRange", codes.GetProperty("lateRate")[0].GetString());
    }

    [Fact]
    public async Task Without_A_Session_Or_An_Antiforgery_Token_The_Late_Rate_Request_Is_Refused()
    {
        var (factory, client) = await StartAsync(signedIn: false);
        await using var _ = factory;
        var (factory2, signedIn) = await StartAsync();
        await using var __ = factory2;

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync("/api/loan/aging", Aging(lateRate: "0.03", latePeriod: "monthly"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await signedIn.PostAsync("/api/loan/aging", Aging(lateRate: "0.03", latePeriod: "monthly"), withCsrf: false)).StatusCode);
    }
}
