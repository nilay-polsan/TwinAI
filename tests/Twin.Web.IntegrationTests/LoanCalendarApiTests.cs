using System.Net;
using System.Text.Json;

namespace Twin.Web.IntegrationTests;

/// <summary>
/// Spec 0054: the optional dates of POST /api/loan/schedule and POST /api/loan/aging. Expected dates and bands were worked out with Python's datetime.
/// 12 000 TRY, no interest, 12 months: 1 000 a month, so every figure is round.
/// </summary>
[Collection(PostgresCollection.Name)]
[Trait("Category", "Integration")]
public class LoanCalendarApiTests(PostgresFixture postgres)
{
    private static Dictionary<string, object?> Schedule(string? startDate = null, string term = "12", string principal = "12000") =>
        Without(new Dictionary<string, object?>
        {
            ["principalTry"] = principal,
            ["rate"] = "0",
            ["ratePeriod"] = "monthly",
            ["termMonths"] = term,
            ["method"] = "annuity",
            ["side"] = "lender",
            ["startDate"] = startDate,
        });

    private static Dictionary<string, object?> Aging(string? startDate = null, string? asOfDate = null, string? asOfMonth = null, string paid = "0", string principal = "12000", string term = "12", string? lateRate = null, string? lateRatePeriod = null) =>
        Without(new Dictionary<string, object?>
        {
            ["principalTry"] = principal,
            ["rate"] = "0",
            ["ratePeriod"] = "monthly",
            ["termMonths"] = term,
            ["method"] = "annuity",
            ["side"] = "lender",
            ["asOfMonth"] = asOfMonth,
            ["paidTry"] = paid,
            ["startDate"] = startDate,
            ["asOfDate"] = asOfDate,
            ["lateRate"] = lateRate,
            ["lateRatePeriod"] = lateRatePeriod,
        });

    // A field the caller left out is left out of the body altogether (the old request shape), not sent as null.
    private static Dictionary<string, object?> Without(Dictionary<string, object?> body) => body.Where(p => p.Value is not null).ToDictionary(p => p.Key, p => p.Value);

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

    private static string[] Names(JsonElement element) => element.EnumerateObject().Select(p => p.Name).ToArray();

    private static JsonElement Band(JsonElement root, string code) =>
        root.GetProperty("buckets").EnumerateArray().Single(b => b.GetProperty("band").GetString() == code);

    private static async Task<JsonElement> Codes(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var doc = await ApiClient.Json(response);
        return doc.RootElement.GetProperty("codes").Clone();
    }

    // PB-1: with no date the response is the response it always was.
    [Fact]
    public async Task Without_A_Start_Date_The_Schedule_Response_Has_No_Date_Anywhere()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.PostAsync("/api/loan/schedule", Schedule());
        var text = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(text);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        // Spec 0053 added the effective rate and the yearly summary to every schedule; the point here is that no date member appears without a start date.
        Assert.Equal(["source", "side", "method", "monthlyRate", "rows", "totals", "effectiveAnnualRate", "yearly"], Names(doc.RootElement));
        Assert.All(doc.RootElement.GetProperty("rows").EnumerateArray(), row =>
            Assert.Equal(["month", "installmentTry", "interestTry", "principalTry", "remainingTry"], Names(row)));
        Assert.DoesNotContain("dueDate", text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task A_Blank_Start_Date_Is_No_Date()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.PostAsync("/api/loan/schedule", Schedule(startDate: "  "));
        using var doc = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.DoesNotContain("dueDate", doc.RootElement.GetProperty("rows")[0].EnumerateObject().Select(p => p.Name));
    }

    [Fact]
    public async Task A_Start_Date_Adds_A_Due_Date_To_Every_Row_And_Changes_No_Figure()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        using var plain = await ApiClient.Json(await client.PostAsync("/api/loan/schedule", Schedule(term: "4")));
        var response = await client.PostAsync("/api/loan/schedule", Schedule(startDate: "2026-01-31", term: "4"));
        using var dated = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var rows = dated.RootElement.GetProperty("rows").EnumerateArray().ToArray();
        Assert.Equal(["2026-02-28", "2026-03-31", "2026-04-30", "2026-05-31"], rows.Select(r => r.GetProperty("dueDate").GetString()));
        Assert.Equal(["month", "installmentTry", "interestTry", "principalTry", "remainingTry", "dueDate"], Names(rows[0]));

        // Every other value is the plain response's, byte for byte.
        var plainRows = plain.RootElement.GetProperty("rows").EnumerateArray().ToArray();
        for (var i = 0; i < rows.Length; i++)
        {
            foreach (var name in new[] { "month", "installmentTry", "interestTry", "principalTry", "remainingTry" })
            {
                Assert.Equal(plainRows[i].GetProperty(name).GetRawText(), rows[i].GetProperty(name).GetRawText());
            }
        }

        Assert.Equal(plain.RootElement.GetProperty("totals").GetRawText(), dated.RootElement.GetProperty("totals").GetRawText());
    }

    [Theory]
    [InlineData("2026-02-30")]
    [InlineData("2026-13-01")]
    [InlineData("31/01/2026")]
    [InlineData("2026-1-5")]
    [InlineData("20260131")]
    [InlineData("abc")]
    [InlineData("2026-01-31T00:00:00")]
    public async Task A_Start_Date_That_Is_Not_A_Calendar_Date_Is_Invalid(string text)
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var codes = await Codes(await client.PostAsync("/api/loan/schedule", Schedule(startDate: text)));

        Assert.Equal("invalidDate", codes.GetProperty("startDate")[0].GetString());
    }

    [Theory]
    [InlineData("1999-12-31")]
    [InlineData("2101-01-01")]
    public async Task A_Start_Date_Outside_2000_To_2100_Is_Out_Of_Range(string text)
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var codes = await Codes(await client.PostAsync("/api/loan/schedule", Schedule(startDate: text)));

        Assert.Equal("outOfRange", codes.GetProperty("startDate")[0].GetString());
    }

    [Fact]
    public async Task The_Start_Date_Is_Judged_With_The_Other_Fields_At_Once()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var codes = await Codes(await client.PostAsync("/api/loan/schedule", Schedule(startDate: "2026-02-30", term: "0", principal: "0")));

        Assert.Equal("invalidDate", codes.GetProperty("startDate")[0].GetString());
        Assert.Equal("outOfRange", codes.GetProperty("term")[0].GetString());
        Assert.Equal("outOfRange", codes.GetProperty("principal")[0].GetString());
    }

    // CB-2: start 31 Jan, today 30 Apr, nothing paid. Due 28 Feb (61 days late), 31 Mar (30) and 30 Apr (0): three instalments due.
    [Fact]
    public async Task Dates_Age_The_Instalments_By_The_Real_Days_Late()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.PostAsync("/api/loan/aging", Aging(startDate: "2026-01-31", asOfDate: "2026-04-30"));
        using var doc = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var root = doc.RootElement;
        Assert.Equal(["source", "side", "method", "asOfMonth", "buckets", "totals", "asOfDate"], Names(root));
        Assert.Equal("2026-04-30", root.GetProperty("asOfDate").GetString());
        Assert.Equal(3, root.GetProperty("asOfMonth").GetInt32());
        Assert.Equal("1000", Band(root, "current").GetProperty("overdueTry").GetString());
        Assert.Equal("1000", Band(root, "days1To30").GetProperty("overdueTry").GetString());
        Assert.Equal("0", Band(root, "days31To60").GetProperty("overdueTry").GetString());
        Assert.Equal("1000", Band(root, "days61To90").GetProperty("overdueTry").GetString());
        Assert.Equal("3000", root.GetProperty("totals").GetProperty("totalOverdueTry").GetString());
        Assert.Equal("9000", root.GetProperty("totals").GetProperty("notYetDueTry").GetString());
        Assert.Equal("9000", root.GetProperty("totals").GetProperty("remainingPrincipalTry").GetString());
    }

    [Fact]
    public async Task Without_Dates_The_Aging_Response_Is_The_Old_One()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.PostAsync("/api/loan/aging", Aging(asOfMonth: "6", paid: "2500"));
        var text = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(text);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(["source", "side", "method", "asOfMonth", "buckets", "totals"], Names(doc.RootElement));
        Assert.Equal(6, doc.RootElement.GetProperty("asOfMonth").GetInt32());
        Assert.DoesNotContain("asOfDate", text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task A_Payment_Covers_The_Oldest_Instalment_First_With_Dates()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        using var doc = await ApiClient.Json(await client.PostAsync("/api/loan/aging", Aging(startDate: "2026-01-31", asOfDate: "2026-04-30", paid: "1500")));

        var root = doc.RootElement;
        Assert.Equal("0", Band(root, "days61To90").GetProperty("overdueTry").GetString());
        Assert.Equal("500", Band(root, "days1To30").GetProperty("overdueTry").GetString());
        Assert.Equal("1000", Band(root, "current").GetProperty("overdueTry").GetString());
    }

    [Theory]
    [InlineData("2026-01-31", null, "asOfDate")]
    [InlineData(null, "2026-04-30", "startDate")]
    public async Task Only_One_Of_The_Two_Dates_Is_Incomplete(string? start, string? asOf, string missing)
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var codes = await Codes(await client.PostAsync("/api/loan/aging", Aging(startDate: start, asOfDate: asOf)));

        Assert.Equal("incompleteDates", codes.GetProperty(missing)[0].GetString());
    }

    [Theory]
    [InlineData("1999-01-01", null, "startDate", "asOfDate")]
    [InlineData(null, "2101-01-01", "asOfDate", "startDate")]
    public async Task A_Lone_Date_Out_Of_Range_Is_Reported_Together_With_The_Missing_One(string? start, string? asOf, string badField, string missingField)
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var codes = await Codes(await client.PostAsync("/api/loan/aging", Aging(startDate: start, asOfDate: asOf)));

        Assert.Equal("outOfRange", codes.GetProperty(badField)[0].GetString());
        Assert.Equal("incompleteDates", codes.GetProperty(missingField)[0].GetString());
    }

    // The engine divides days by 30 in decimal, which leaves a ~1e-24 tail (60.99999...): compare as numbers, not as text.
    private static void AssertNear(decimal expected, string? text) =>
        Assert.InRange(decimal.Parse(text!, System.Globalization.CultureInfo.InvariantCulture), expected - 0.000000001m, expected + 0.000000001m);

    // Spec 0054 with spec 0052: real calendar days with a late rate. Start 31 Jan, today 30 Apr, nothing paid, 3 % a month: the 28 Feb instalment is 61 days late
    // (1000 x 0.03 x 61/30 = 61), the 31 Mar one 30 days (30), the 30 Apr one 0 days (none).
    [Fact]
    public async Task A_Late_Rate_Works_With_Dates_And_Uses_The_Real_Days()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        using var doc = await ApiClient.Json(await client.PostAsync("/api/loan/aging", Aging(startDate: "2026-01-31", asOfDate: "2026-04-30", lateRate: "0.03", lateRatePeriod: "monthly")));

        var root = doc.RootElement;
        AssertNear(61m, Band(root, "days61To90").GetProperty("lateInterestTry").GetString());
        AssertNear(30m, Band(root, "days1To30").GetProperty("lateInterestTry").GetString());
        AssertNear(91m, root.GetProperty("totals").GetProperty("totalLateInterestTry").GetString());
        Assert.Equal("2026-04-30", root.GetProperty("asOfDate").GetString());
    }

    [Fact]
    public async Task Dates_And_A_Month_Together_Conflict()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var codes = await Codes(await client.PostAsync("/api/loan/aging", Aging(startDate: "2026-01-31", asOfDate: "2026-04-30", asOfMonth: "3")));

        Assert.Equal("conflictingAsOf", codes.GetProperty("asOfMonth")[0].GetString());
    }

    [Fact]
    public async Task Today_Before_The_Start_Date_Is_Out_Of_Range()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var codes = await Codes(await client.PostAsync("/api/loan/aging", Aging(startDate: "2026-03-01", asOfDate: "2026-02-28")));

        Assert.Equal("outOfRange", codes.GetProperty("asOfDate")[0].GetString());
    }

    [Fact]
    public async Task Invalid_Dates_Are_Reported_With_The_Other_Errors_At_Once()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var codes = await Codes(await client.PostAsync("/api/loan/aging", Aging(startDate: "2026-02-30", asOfDate: "nope", paid: "-1", principal: "0")));

        Assert.Equal("invalidDate", codes.GetProperty("startDate")[0].GetString());
        Assert.Equal("invalidDate", codes.GetProperty("asOfDate")[0].GetString());
        Assert.Equal("outOfRange", codes.GetProperty("paidTry")[0].GetString());
        Assert.Equal("outOfRange", codes.GetProperty("principal")[0].GetString());
    }

    [Fact]
    public async Task A_Payment_Above_The_Plan_Is_Still_Refused_With_Dates()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var codes = await Codes(await client.PostAsync("/api/loan/aging", Aging(startDate: "2026-01-31", asOfDate: "2026-04-30", paid: "12000.01")));

        Assert.Equal("outOfRange", codes.GetProperty("paidTry")[0].GetString());
    }

    [Fact]
    public async Task Without_A_Session_Dated_Requests_Are_Unauthorized()
    {
        var (factory, client) = await StartAsync(signedIn: false);
        await using var _ = factory;

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync("/api/loan/schedule", Schedule(startDate: "2026-01-31"))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync("/api/loan/aging", Aging(startDate: "2026-01-31", asOfDate: "2026-04-30"))).StatusCode);
    }

    [Fact]
    public async Task A_Dated_Request_Without_The_Antiforgery_Token_Is_Refused()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync("/api/loan/aging", Aging(startDate: "2026-01-31", asOfDate: "2026-04-30"), withCsrf: false)).StatusCode);
    }
}
