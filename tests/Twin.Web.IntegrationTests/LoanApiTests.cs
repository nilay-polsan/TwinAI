using System.Globalization;
using System.Net;
using System.Text.Json;

namespace Twin.Web.IntegrationTests;

/// <summary>Spec 0044, CB-5: POST /api/loan/schedule.</summary>
[Collection(PostgresCollection.Name)]
[Trait("Category", "Integration")]
public class LoanApiTests(PostgresFixture postgres)
{
    private static object Loan(string principal = "10000", string rate = "0.02", string period = "monthly", string term = "12", string method = "annuity", string side = "lender") =>
        new { principalTry = principal, rate, ratePeriod = period, termMonths = term, method, side };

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

    private static decimal Money(JsonElement element) => decimal.Parse(element.GetString()!, CultureInfo.InvariantCulture);

    [Fact]
    public async Task A_Valid_Loan_Gets_The_Schedule_With_Money_As_Strings()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.PostAsync("/api/loan/schedule", Loan());
        using var doc = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var root = doc.RootElement;
        Assert.Equal("Synthetic", root.GetProperty("dataSource").GetString());
        Assert.Equal("lender", root.GetProperty("side").GetString());
        Assert.Equal("annuity", root.GetProperty("method").GetString());
        Assert.Equal("0.02", root.GetProperty("monthlyRate").GetString());
        var rows = root.GetProperty("rows");
        Assert.Equal(12, rows.GetArrayLength());
        var first = rows[0];
        Assert.Equal(1, first.GetProperty("month").GetInt32());
        Assert.Equal(JsonValueKind.String, first.GetProperty("installmentTry").ValueKind);
        Assert.Equal(945.60m, decimal.Round(Money(first.GetProperty("installmentTry")), 2));
        Assert.Equal("200", first.GetProperty("interestTry").GetString());
        Assert.Equal("0", rows[11].GetProperty("remainingTry").GetString());
        var totals = root.GetProperty("totals");
        Assert.Equal(JsonValueKind.String, totals.GetProperty("totalInterestTry").ValueKind);
        Assert.InRange(Math.Abs(Money(totals.GetProperty("totalPaymentTry")) - (10_000m + Money(totals.GetProperty("totalInterestTry")))), 0m, 0.000000001m);
    }

    [Theory]
    [InlineData("equalPrincipal")]
    [InlineData("bullet")]
    public async Task Every_Method_Is_Accepted_And_Echoed(string method)
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.PostAsync("/api/loan/schedule", Loan(method: method, term: "3"));
        using var doc = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(method, doc.RootElement.GetProperty("method").GetString());
        Assert.Equal(3, doc.RootElement.GetProperty("rows").GetArrayLength());
    }

    [Fact]
    public async Task An_Annual_Rate_Is_Divided_By_Twelve()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        using var doc = await ApiClient.Json(await client.PostAsync("/api/loan/schedule", Loan(rate: "0.24", period: "annual")));

        Assert.Equal("0.02", doc.RootElement.GetProperty("monthlyRate").GetString());
    }

    // CB-5: the side labels the screen; it never changes a figure.
    [Fact]
    public async Task The_Side_Is_Echoed_And_Changes_No_Figure()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        using var lender = await ApiClient.Json(await client.PostAsync("/api/loan/schedule", Loan(side: "lender")));
        using var borrower = await ApiClient.Json(await client.PostAsync("/api/loan/schedule", Loan(side: "borrower")));

        Assert.Equal("lender", lender.RootElement.GetProperty("side").GetString());
        Assert.Equal("borrower", borrower.RootElement.GetProperty("side").GetString());
        Assert.Equal(lender.RootElement.GetProperty("rows").GetRawText(), borrower.RootElement.GetProperty("rows").GetRawText());
        Assert.Equal(lender.RootElement.GetProperty("totals").GetRawText(), borrower.RootElement.GetProperty("totals").GetRawText());
    }

    // CB-4, CB-5: every error at once, the same shape as /api/simulate (field → Turkish message, field → stable code).
    [Fact]
    public async Task Invalid_Values_Are_Answered_All_At_Once_With_Codes_And_Turkish_Messages()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.PostAsync("/api/loan/schedule", Loan(principal: "0", rate: "1.5", period: "weekly", term: "361", method: "balloon", side: "bank"));
        using var doc = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var codes = doc.RootElement.GetProperty("codes");
        foreach (var field in new[] { "principal", "rate", "ratePeriod", "term", "method", "side" })
        {
            Assert.Equal("outOfRange", codes.GetProperty(field)[0].GetString());
        }

        var errors = doc.RootElement.GetProperty("errors");
        Assert.Equal("Vade 1 ile 360 ay arasında olmalıdır.", errors.GetProperty("term")[0].GetString());
        Assert.Equal("Faiz oranı %0 ile %100 arasında olmalıdır.", errors.GetProperty("rate")[0].GetString());
    }

    [Fact]
    public async Task A_Field_That_Cannot_Be_Read_Does_Not_Hide_The_Others()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.PostAsync("/api/loan/schedule", Loan(principal: "abc", rate: "0.2", term: "12.5"));
        using var doc = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var codes = doc.RootElement.GetProperty("codes");
        Assert.Equal("notANumber", codes.GetProperty("principal")[0].GetString());
        Assert.Equal("notAnInteger", codes.GetProperty("term")[0].GetString());
        Assert.False(codes.TryGetProperty("rate", out var rateErrors), "rate was read, it must not be an error: " + rateErrors);
    }

    [Fact]
    public async Task A_Body_Without_Fields_Is_Answered_With_The_Required_Errors()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.PostAsync("/api/loan/schedule", new { });
        using var doc = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var codes = doc.RootElement.GetProperty("codes");
        foreach (var field in new[] { "principal", "rate", "ratePeriod", "term", "method", "side" })
        {
            Assert.Equal("required", codes.GetProperty(field)[0].GetString());
        }
    }

    [Fact]
    public async Task A_Result_That_Does_Not_Fit_Is_Refused_Not_A_500()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.PostAsync("/api/loan/schedule", Loan(principal: "1000000000000", rate: "1", term: "360"));
        using var doc = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("resultTooLarge", doc.RootElement.GetProperty("codes").GetProperty("result")[0].GetString());
    }

    [Fact]
    public async Task Without_A_Session_The_Endpoint_Is_Unauthorized()
    {
        var (factory, client) = await StartAsync(signedIn: false);
        await using var _ = factory;

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync("/api/loan/schedule", Loan())).StatusCode);
    }

    [Fact]
    public async Task Without_An_Antiforgery_Token_The_Request_Is_Rejected()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync("/api/loan/schedule", Loan(), withCsrf: false)).StatusCode);
    }
}
