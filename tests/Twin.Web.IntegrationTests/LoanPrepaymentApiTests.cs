using System.Net;
using System.Text.Json;

namespace Twin.Web.IntegrationTests;

/// <summary>Spec 0051, CB-5: POST /api/loan/prepayment.</summary>
[Collection(PostgresCollection.Name)]
[Trait("Category", "Integration")]
public class LoanPrepaymentApiTests(PostgresFixture postgres)
{
    // 12 000 TRY, 1 % a month, 12 months, equal principal: 1 000 principal a month, so every expected figure is round and worked out by hand.
    private static object Prepay(
        string principal = "12000",
        string rate = "0.01",
        string period = "monthly",
        string term = "12",
        string method = "equalPrincipal",
        string side = "lender",
        string month = "4",
        string extra = "3000",
        string effect = "shortenTerm") =>
        new { principalTry = principal, rate, ratePeriod = period, termMonths = term, method, side, extraMonth = month, extraTry = extra, effect };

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

    [Fact]
    public async Task A_Valid_Request_Gets_The_New_Plan_And_The_Totals_With_Money_As_Strings()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.PostAsync("/api/loan/prepayment", Prepay());
        using var doc = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var root = doc.RootElement;
        Assert.Equal("Synthetic", root.GetProperty("source").GetString());
        Assert.Equal("lender", root.GetProperty("side").GetString());
        Assert.Equal("equalPrincipal", root.GetProperty("method").GetString());
        Assert.Equal("shortenTerm", root.GetProperty("effect").GetString());
        Assert.Equal("0.01", root.GetProperty("monthlyRate").GetString());
        Assert.Equal(3, root.GetProperty("monthsSaved").GetInt32());

        // Nine months: the first four are the original plan, month 4 carries the 3 000, five more follow; the last one is 1 000 + 10 interest.
        var rows = root.GetProperty("rows").EnumerateArray().ToList();
        Assert.Equal(9, rows.Count);
        Assert.Equal(("4", "3000", "5000"), (rows[3].GetProperty("month").GetInt32().ToString(), rows[3].GetProperty("extraPaymentTry").GetString()!, rows[3].GetProperty("remainingTry").GetString()!));
        Assert.Equal("0", rows[0].GetProperty("extraPaymentTry").GetString());
        Assert.Equal("1010", rows[^1].GetProperty("installmentTry").GetString());
        Assert.Equal("0", rows[^1].GetProperty("remainingTry").GetString());
        Assert.Equal(JsonValueKind.String, rows[0].GetProperty("installmentTry").ValueKind);

        var totals = root.GetProperty("totals");
        Assert.Equal("570", totals.GetProperty("totalInterestTry").GetString());
        Assert.Equal("12570", totals.GetProperty("totalPaymentTry").GetString());
        Assert.Equal("780", totals.GetProperty("originalTotalInterestTry").GetString());
        Assert.Equal("12780", totals.GetProperty("originalTotalPaymentTry").GetString());
        Assert.Equal("210", totals.GetProperty("interestDifferenceTry").GetString());
    }

    [Fact]
    public async Task Lowering_The_Instalment_Keeps_The_Term()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        using var doc = await ApiClient.Json(await client.PostAsync("/api/loan/prepayment", Prepay(effect: "lowerInstallment")));

        var root = doc.RootElement;
        Assert.Equal("lowerInstallment", root.GetProperty("effect").GetString());
        Assert.Equal(0, root.GetProperty("monthsSaved").GetInt32());
        Assert.Equal(12, root.GetProperty("rows").GetArrayLength());
        Assert.Equal("645", root.GetProperty("totals").GetProperty("totalInterestTry").GetString());
        Assert.Equal("135", root.GetProperty("totals").GetProperty("interestDifferenceTry").GetString());
    }

    [Theory]
    [InlineData("annuity")]
    [InlineData("equalPrincipal")]
    public async Task Every_Method_That_Can_Shorten_Is_Accepted_And_Echoed(string method)
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.PostAsync("/api/loan/prepayment", Prepay(method: method));
        using var doc = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(method, doc.RootElement.GetProperty("method").GetString());
    }

    [Fact]
    public async Task A_Bullet_Loan_Can_Lower_The_Instalment_But_Not_Shorten_The_Term()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var lower = await client.PostAsync("/api/loan/prepayment", Prepay(method: "bullet", term: "6", month: "2", extra: "4000", effect: "lowerInstallment", principal: "10000", rate: "0.02"));
        using var lowerDoc = await ApiClient.Json(lower);
        var shorten = await client.PostAsync("/api/loan/prepayment", Prepay(method: "bullet", effect: "shortenTerm"));
        using var shortenDoc = await ApiClient.Json(shorten);

        Assert.Equal(HttpStatusCode.OK, lower.StatusCode);
        Assert.Equal("320", lowerDoc.RootElement.GetProperty("totals").GetProperty("interestDifferenceTry").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, shorten.StatusCode);
        Assert.Equal("unsupportedEffect", shortenDoc.RootElement.GetProperty("codes").GetProperty("effect")[0].GetString());
        Assert.Equal("Tek ödemeli borçta vade kısaltılamaz; taksiti düşürmeyi seçin.", shortenDoc.RootElement.GetProperty("errors").GetProperty("effect")[0].GetString());
    }

    // The side labels the screen; it never changes a figure.
    [Fact]
    public async Task The_Side_Is_Echoed_And_Changes_No_Figure()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        using var lender = await ApiClient.Json(await client.PostAsync("/api/loan/prepayment", Prepay(side: "lender")));
        using var borrower = await ApiClient.Json(await client.PostAsync("/api/loan/prepayment", Prepay(side: "borrower")));

        Assert.Equal("borrower", borrower.RootElement.GetProperty("side").GetString());
        Assert.Equal(lender.RootElement.GetProperty("rows").GetRawText(), borrower.RootElement.GetProperty("rows").GetRawText());
        Assert.Equal(lender.RootElement.GetProperty("totals").GetRawText(), borrower.RootElement.GetProperty("totals").GetRawText());
    }

    // CB-4, CB-5: every error at once, the same shape as the other endpoints (field → Turkish message, field → stable code).
    [Fact]
    public async Task Invalid_Values_Are_Answered_All_At_Once_With_Codes_And_Turkish_Messages()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.PostAsync("/api/loan/prepayment", Prepay(month: "12", extra: "0", effect: "stretch"));
        using var doc = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var codes = doc.RootElement.GetProperty("codes");
        Assert.Equal("outOfRange", codes.GetProperty("extraMonth")[0].GetString());
        Assert.Equal("outOfRange", codes.GetProperty("extraTry")[0].GetString());
        Assert.Equal("unknownEffect", codes.GetProperty("effect")[0].GetString());
        var errors = doc.RootElement.GetProperty("errors");
        Assert.Equal("Ek ödeme ayı 1 ile vadenin bir eksiği arasında olmalıdır.", errors.GetProperty("extraMonth")[0].GetString());
        Assert.Equal("Ek ödeme 0'dan büyük olmalı ve o ayın sonundaki kalan anaparayı geçmemelidir.", errors.GetProperty("extraTry")[0].GetString());
    }

    // Spec 0051, CB-1: the balance after month 4 is 8 000; up to half a cent over it is accepted (and closes the loan), a little more is refused.
    [Fact]
    public async Task An_Extra_Payment_Up_To_Half_A_Cent_Over_The_Balance_Is_Accepted_And_A_Little_More_Is_Refused()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var accepted = await client.PostAsync("/api/loan/prepayment", Prepay(extra: "8000.005"));
        using var closed = await ApiClient.Json(accepted);
        using var refused = await ApiClient.Json(await client.PostAsync("/api/loan/prepayment", Prepay(extra: "8000.005001")));

        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
        Assert.Equal(4, closed.RootElement.GetProperty("rows").GetArrayLength());
        Assert.Equal("8000", closed.RootElement.GetProperty("rows")[3].GetProperty("extraPaymentTry").GetString());
        Assert.Equal(8, closed.RootElement.GetProperty("monthsSaved").GetInt32());
        Assert.Equal("outOfRange", refused.RootElement.GetProperty("codes").GetProperty("extraTry")[0].GetString());
    }

    // A field that cannot be read does not hide the others, and a plan field that failed does not make the month or the amount wrong against a plan that was never read.
    [Fact]
    public async Task A_Field_That_Cannot_Be_Read_Does_Not_Hide_Or_Invent_Other_Errors()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.PostAsync("/api/loan/prepayment", Prepay(term: "abc", month: "8", extra: "5000", principal: "12.5.1"));
        using var doc = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var codes = doc.RootElement.GetProperty("codes");
        Assert.Equal("notANumber", codes.GetProperty("term")[0].GetString());
        Assert.Equal("notANumber", codes.GetProperty("principal")[0].GetString());
        Assert.False(codes.TryGetProperty("extraMonth", out var month), "the month was read and the term was not: it must not be judged against a placeholder: " + month);
        Assert.False(codes.TryGetProperty("extraTry", out var extra), "the amount was read and the plan was not: it must not be judged against a placeholder: " + extra);
    }

    [Fact]
    public async Task A_Fractional_Month_Is_Not_An_Integer()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        using var doc = await ApiClient.Json(await client.PostAsync("/api/loan/prepayment", Prepay(month: "3.5")));

        Assert.Equal("notAnInteger", doc.RootElement.GetProperty("codes").GetProperty("extraMonth")[0].GetString());
        Assert.Equal("Ek ödeme ayı tam sayı olmalıdır.", doc.RootElement.GetProperty("errors").GetProperty("extraMonth")[0].GetString());
    }

    [Fact]
    public async Task A_Body_Without_Fields_Is_Answered_With_The_Required_Errors()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.PostAsync("/api/loan/prepayment", new { });
        using var doc = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var codes = doc.RootElement.GetProperty("codes");
        foreach (var field in new[] { "principal", "rate", "ratePeriod", "term", "method", "side", "extraMonth", "extraTry", "effect" })
        {
            Assert.Equal("required", codes.GetProperty(field)[0].GetString());
        }
    }

    [Fact]
    public async Task A_Result_That_Does_Not_Fit_Is_Refused_Not_A_500()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.PostAsync("/api/loan/prepayment", Prepay(principal: "1000000000000", rate: "1", term: "360", method: "annuity", month: "10", extra: "1"));
        using var doc = await ApiClient.Json(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("resultTooLarge", doc.RootElement.GetProperty("codes").GetProperty("result")[0].GetString());
    }

    [Fact]
    public async Task Without_A_Session_The_Endpoint_Is_Unauthorized()
    {
        var (factory, client) = await StartAsync(signedIn: false);
        await using var _ = factory;

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync("/api/loan/prepayment", Prepay())).StatusCode);
    }

    [Fact]
    public async Task Without_An_Antiforgery_Token_The_Request_Is_Rejected()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync("/api/loan/prepayment", Prepay(), withCsrf: false)).StatusCode);
    }
}
