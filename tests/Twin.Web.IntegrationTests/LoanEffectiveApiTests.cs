using System.Globalization;
using System.Net;
using System.Text.Json;

namespace Twin.Web.IntegrationTests;

/// <summary>Spec 0053, CB-1: POST /api/loan/schedule also carries the effective yearly rate and the yearly summary; every field it had is unchanged.</summary>
[Collection(PostgresCollection.Name)]
[Trait("Category", "Integration")]
public class LoanEffectiveApiTests(PostgresFixture postgres)
{
    private static object Loan(string term = "12", string method = "annuity", string rate = "0.02", string period = "monthly") =>
        new { principalTry = "10000", rate, ratePeriod = period, termMonths = term, method, side = "lender" };

    private async Task<(TwinFactory Factory, ApiClient Client)> StartAsync()
    {
        var factory = new TwinFactory(await postgres.CreateDatabaseAsync());
        var client = new ApiClient(factory.CreateClient());
        Assert.Equal(HttpStatusCode.OK, (await client.LoginAsync()).StatusCode);
        return (factory, client);
    }

    private static decimal Money(JsonElement element) => decimal.Parse(element.GetString()!, CultureInfo.InvariantCulture);

    [Fact]
    public async Task The_Schedule_Carries_The_Effective_Rate_As_A_String_And_Keeps_Every_Earlier_Field()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.PostAsync("/api/loan/schedule", Loan());
        using var doc = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var root = doc.RootElement;
        var effective = root.GetProperty("effectiveAnnualRate");
        Assert.Equal(JsonValueKind.String, effective.ValueKind);
        Assert.Equal("0.268241794562545318301696", effective.GetString());

        // Every field of spec 0044 is still there, with the same shape.
        Assert.Equal("Synthetic", root.GetProperty("source").GetString());
        Assert.Equal("lender", root.GetProperty("side").GetString());
        Assert.Equal("annuity", root.GetProperty("method").GetString());
        Assert.Equal("0.02", root.GetProperty("monthlyRate").GetString());
        Assert.Equal(12, root.GetProperty("rows").GetArrayLength());
        Assert.Equal("200", root.GetProperty("rows")[0].GetProperty("interestTry").GetString());
        Assert.Equal(JsonValueKind.String, root.GetProperty("totals").GetProperty("totalInterestTry").ValueKind);
        Assert.Equal(JsonValueKind.String, root.GetProperty("totals").GetProperty("totalPaymentTry").ValueKind);
    }

    [Fact]
    public async Task A_Yearly_Rate_Gets_The_Effective_Rate_Of_Its_Monthly_Twelfth()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.PostAsync("/api/loan/schedule", Loan(rate: "0.24", period: "annual"));
        using var doc = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("0.02", doc.RootElement.GetProperty("monthlyRate").GetString());
        Assert.Equal("0.268241794562545318301696", doc.RootElement.GetProperty("effectiveAnnualRate").GetString());
    }

    [Fact]
    public async Task The_Yearly_Summary_Has_One_Block_Per_Twelve_Months_And_Adds_Up_To_The_Totals()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.PostAsync("/api/loan/schedule", Loan(term: "30", method: "equalPrincipal"));
        using var doc = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var root = doc.RootElement;
        var yearly = root.GetProperty("yearly");
        Assert.Equal(3, yearly.GetArrayLength());
        Assert.Equal([1, 2, 3], yearly.EnumerateArray().Select(y => y.GetProperty("year").GetInt32()));
        Assert.Equal([12, 12, 6], yearly.EnumerateArray().Select(y => y.GetProperty("months").GetInt32()));

        var first = yearly[0];
        Assert.Equal(JsonValueKind.String, first.GetProperty("interestTry").ValueKind);
        Assert.Equal(JsonValueKind.String, first.GetProperty("principalTry").ValueKind);
        Assert.Equal(JsonValueKind.String, first.GetProperty("paymentTry").ValueKind);
        Assert.Equal(JsonValueKind.String, first.GetProperty("endingBalanceTry").ValueKind);
        Assert.InRange(Math.Abs(Money(first.GetProperty("interestTry")) - 1960m), 0m, 0.000000001m);
        Assert.InRange(Math.Abs(Money(first.GetProperty("endingBalanceTry")) - 6000m), 0m, 0.000000001m);
        Assert.Equal("0", yearly[2].GetProperty("endingBalanceTry").GetString());

        // The years add up to the totals the schedule reports (strings are exact decimals, so the sum is exact too).
        var interest = yearly.EnumerateArray().Sum(y => Money(y.GetProperty("interestTry")));
        var payment = yearly.EnumerateArray().Sum(y => Money(y.GetProperty("paymentTry")));
        Assert.Equal(Money(root.GetProperty("totals").GetProperty("totalInterestTry")), interest);
        Assert.Equal(Money(root.GetProperty("totals").GetProperty("totalPaymentTry")), payment);
    }

    [Fact]
    public async Task A_Short_Plan_Has_A_Single_Year()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.PostAsync("/api/loan/schedule", Loan(term: "6", method: "bullet"));
        using var doc = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var year = Assert.Single(doc.RootElement.GetProperty("yearly").EnumerateArray());
        Assert.Equal(6, year.GetProperty("months").GetInt32());
        Assert.Equal("0", year.GetProperty("endingBalanceTry").GetString());
    }

    [Fact]
    public async Task A_Bad_Loan_Is_Still_A_400_Without_The_New_Fields()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.PostAsync("/api/loan/schedule", Loan(term: "0"));
        using var doc = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(doc.RootElement.TryGetProperty("effectiveAnnualRate", out var effectiveField));
        Assert.False(doc.RootElement.TryGetProperty("yearly", out var yearlyField));
    }
}
