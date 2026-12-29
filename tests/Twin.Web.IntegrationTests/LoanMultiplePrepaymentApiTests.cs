using System.Net;
using System.Text.Json;

namespace Twin.Web.IntegrationTests;

/// <summary>Spec 0083, CB-4: POST /api/loan/prepayment with the <c>prepayments</c> list.</summary>
[Collection(PostgresCollection.Name)]
[Trait("Category", "Integration")]
public class LoanMultiplePrepaymentApiTests(PostgresFixture postgres)
{
    // 12 000 TRY, 1 % a month, 12 months, equal principal: 1 000 principal a month, round figures worked out by hand.
    private static Dictionary<string, object> Loan(string effect = "shortenTerm") => new()
    {
        ["principalTry"] = "12000",
        ["rate"] = "0.01",
        ["ratePeriod"] = "monthly",
        ["termMonths"] = "12",
        ["method"] = "equalPrincipal",
        ["side"] = "lender",
        ["effect"] = effect,
    };

    private static object List(params (string Month, string Amount)[] items) =>
        new Dictionary<string, object>(Loan()) { ["prepayments"] = items.Select(i => new { month = i.Month, amount = i.Amount }).ToArray() };

    private async Task<(TwinFactory Factory, ApiClient Client)> StartAsync()
    {
        var factory = new TwinFactory(await postgres.CreateDatabaseAsync());
        var client = new ApiClient(factory.CreateClient());
        Assert.Equal(HttpStatusCode.OK, (await client.LoginAsync()).StatusCode);
        return (factory, client);
    }

    [Fact]
    public async Task Two_Payments_Get_One_Plan_With_Both_On_Their_Months_And_The_Same_Response_Shape()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.PostAsync("/api/loan/prepayment", List(("4", "3000"), ("7", "2000")));
        using var doc = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var root = doc.RootElement;
        Assert.Equal("shortenTerm", root.GetProperty("effect").GetString());
        Assert.Equal(5, root.GetProperty("monthsSaved").GetInt32());
        var rows = root.GetProperty("rows").EnumerateArray().ToList();
        Assert.Equal(7, rows.Count);
        Assert.Equal("3000", rows[3].GetProperty("extraPaymentTry").GetString());
        Assert.Equal("2000", rows[6].GetProperty("extraPaymentTry").GetString());
        Assert.Equal("0", rows[6].GetProperty("remainingTry").GetString());
        var totals = root.GetProperty("totals");
        Assert.Equal("540", totals.GetProperty("totalInterestTry").GetString());
        Assert.Equal("12540", totals.GetProperty("totalPaymentTry").GetString());
        Assert.Equal("780", totals.GetProperty("originalTotalInterestTry").GetString());
        Assert.Equal("240", totals.GetProperty("interestDifferenceTry").GetString());
    }

    [Fact]
    public async Task A_List_Of_One_Gives_The_Same_Body_As_The_Flat_Fields_Byte_For_Byte()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var flat = new Dictionary<string, object>(Loan()) { ["extraMonth"] = "4", ["extraTry"] = "3000" };
        var flatBody = await (await client.PostAsync("/api/loan/prepayment", flat)).Content.ReadAsStringAsync();
        var listBody = await (await client.PostAsync("/api/loan/prepayment", List(("4", "3000")))).Content.ReadAsStringAsync();

        Assert.Contains("\"rows\"", flatBody, StringComparison.Ordinal);
        Assert.Equal(flatBody, listBody);
    }

    [Fact]
    public async Task The_Flat_Fields_And_The_List_Together_Are_Refused_As_Ambiguous()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var both = new Dictionary<string, object>((Dictionary<string, object>)List(("4", "3000"))) { ["extraMonth"] = "4", ["extraTry"] = "3000" };
        var response = await client.PostAsync("/api/loan/prepayment", both);
        using var doc = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("ambiguousPrepayment", doc.RootElement.GetProperty("codes").GetProperty("prepayments")[0].GetString());
        Assert.False(string.IsNullOrWhiteSpace(doc.RootElement.GetProperty("errors").GetProperty("prepayments")[0].GetString()));
    }

    [Fact]
    public async Task Errors_Name_The_Item_And_Come_In_Turkish()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.PostAsync("/api/loan/prepayment", List(("7", "1000"), ("7", "9999999"), ("9", "100.1234567")));
        using var doc = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var codes = doc.RootElement.GetProperty("codes");
        var errors = doc.RootElement.GetProperty("errors");
        Assert.Equal("outOfRange", codes.GetProperty("prepayments[1].month")[0].GetString());
        Assert.Equal("tooManyDecimals", codes.GetProperty("prepayments[2].amount")[0].GetString());
        Assert.Contains("bir öncekinden büyük", errors.GetProperty("prepayments[1].month")[0].GetString(), StringComparison.Ordinal);
        Assert.Contains("6 ondalık", errors.GetProperty("prepayments[2].amount")[0].GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_Payment_That_Does_Not_Fit_The_Plan_The_Earlier_Ones_Left_Is_Refused_By_Its_Place()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        // After 3 000 in month 4 the balance of month 7 is 2 000 before the payment, so 2 001 is over it.
        var response = await client.PostAsync("/api/loan/prepayment", List(("4", "3000"), ("7", "2001")));
        using var doc = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("outOfRange", doc.RootElement.GetProperty("codes").GetProperty("prepayments[1].amount")[0].GetString());
    }

    [Fact]
    public async Task An_Empty_List_Is_Refused()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.PostAsync("/api/loan/prepayment", List());
        using var doc = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("outOfRange", doc.RootElement.GetProperty("codes").GetProperty("prepayments")[0].GetString());
    }

    [Fact]
    public async Task Simple_Interest_Is_Still_Refused_For_A_List()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var request = new Dictionary<string, object>((Dictionary<string, object>)List(("4", "1000"), ("7", "1000"))) { ["interestKind"] = "simple" };
        var response = await client.PostAsync("/api/loan/prepayment", request);
        using var doc = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("unsupportedInterestKind", doc.RootElement.GetProperty("codes").GetProperty("interestKind")[0].GetString());
    }

    [Fact]
    public async Task The_Request_Needs_A_Session_Like_The_Other_Loan_Endpoints()
    {
        var factory = new TwinFactory(await postgres.CreateDatabaseAsync());
        await using var _ = factory;
        var client = new ApiClient(factory.CreateClient());

        var response = await client.PostAsync("/api/loan/prepayment", List(("4", "3000")));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
