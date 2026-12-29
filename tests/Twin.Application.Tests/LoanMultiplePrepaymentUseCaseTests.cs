using Twin.Application;
using Twin.Simulation;

namespace Twin.Application.Tests;

/// <summary>Spec 0083, CB-2, CB-4: the <c>prepayments</c> list of the prepayment request, read and judged by the use case (no HTTP, no database).</summary>
public class LoanMultiplePrepaymentUseCaseTests
{
    // 12 000 TRY, 1 % a month, 12 months, equal principal: 1 000 principal a month, round figures.
    private static LoanPrepaymentRequest Request(IReadOnlyList<PrepaymentItemRequest?>? list, string? month = null, string? amount = null, string effect = "shortenTerm", string principal = "12000", string term = "12") =>
        new(principal, "0.01", "monthly", term, "equalPrincipal", "lender", month, amount, effect, null, list);

    private static PrepaymentItemRequest Item(string month, string amount) => new(month, amount);

    private static string[] Codes(Result<LoanPrepaymentResponse> result) => [.. result.Errors.Select(e => $"{e.Field}:{e.Code}")];

    [Fact]
    public void A_List_Of_Two_Gets_The_Plan_The_Engine_Makes_For_Both()
    {
        var result = new LoanPrepaymentUseCase().Execute(Request([Item("4", "3000"), Item("7", "2000")]));

        Assert.True(result.IsSuccess);
        Assert.Equal("shortenTerm", result.Value!.Effect);
        Assert.Equal(7, result.Value.Plan.Rows.Count);
        Assert.Equal(540m, result.Value.Plan.TotalInterestTry);
        Assert.Equal(240m, result.Value.Plan.InterestDifferenceTry);
    }

    [Fact]
    public void A_List_Of_One_Equals_The_Flat_Fields()
    {
        var flat = new LoanPrepaymentUseCase().Execute(Request(null, "4", "3000")).Value!;
        var listed = new LoanPrepaymentUseCase().Execute(Request([Item("4", "3000")])).Value!;

        Assert.Equal(flat.Plan.Rows, listed.Plan.Rows);
        Assert.Equal((flat.Plan.TotalInterestTry, flat.Plan.TotalPaymentTry, flat.Plan.InterestDifferenceTry, flat.Plan.MonthsSaved),
            (listed.Plan.TotalInterestTry, listed.Plan.TotalPaymentTry, listed.Plan.InterestDifferenceTry, listed.Plan.MonthsSaved));
    }

    [Fact]
    public void The_Flat_Fields_And_The_List_Together_Are_Ambiguous()
    {
        Assert.Equal(["prepayments:ambiguousPrepayment"], Codes(new LoanPrepaymentUseCase().Execute(Request([Item("4", "3000")], month: "4", amount: "3000"))));
        Assert.Contains("prepayments:ambiguousPrepayment", Codes(new LoanPrepaymentUseCase().Execute(Request([Item("4", "3000")], month: "5"))));
        Assert.Contains("prepayments:ambiguousPrepayment", Codes(new LoanPrepaymentUseCase().Execute(Request([Item("4", "3000")], amount: "5"))));
    }

    [Fact]
    public void Without_A_List_The_Flat_Fields_Are_Required_As_Before()
    {
        Assert.Equal(["extraMonth:required", "extraTry:required"], Codes(new LoanPrepaymentUseCase().Execute(Request(null))));
    }

    [Fact]
    public void An_Empty_List_And_One_Over_The_Limit_Are_Refused()
    {
        Assert.Equal(["prepayments:outOfRange"], Codes(new LoanPrepaymentUseCase().Execute(Request([]))));

        var many = Enumerable.Range(1, 61).Select(m => Item(m.ToString(System.Globalization.CultureInfo.InvariantCulture), "1")).ToArray();
        Assert.Equal(["prepayments:outOfRange"], Codes(new LoanPrepaymentUseCase().Execute(Request(many, principal: "1000000", term: "120"))));
    }

    [Fact]
    public void What_Does_Not_Parse_Is_Named_By_Its_Place_And_The_Rest_Of_The_List_Is_Not_Judged_On_Placeholders()
    {
        var result = new LoanPrepaymentUseCase().Execute(Request([Item("4", "3000"), Item("x", ""), Item("7", "2000")]));

        Assert.Equal(["prepayments[1].month:notANumber", "prepayments[1].amount:required"], Codes(result));
    }

    [Fact]
    public void A_Fraction_Of_A_Month_Is_Not_An_Integer_And_A_Missing_Item_Is_Required()
    {
        Assert.Equal(["prepayments[0].month:notAnInteger"], Codes(new LoanPrepaymentUseCase().Execute(Request([Item("4.5", "3000")]))));
        Assert.Equal(["prepayments[0].month:required", "prepayments[0].amount:required"], Codes(new LoanPrepaymentUseCase().Execute(Request([null]))));
    }

    [Fact]
    public void The_Engine_Errors_Of_The_List_Come_Back_By_Place()
    {
        Assert.Equal(["prepayments[1].month:outOfRange"], Codes(new LoanPrepaymentUseCase().Execute(Request([Item("7", "1000"), Item("7", "1000")]))));
        Assert.Equal(["prepayments[1].amount:outOfRange"], Codes(new LoanPrepaymentUseCase().Execute(Request([Item("4", "3000"), Item("7", "9999")]))));
    }

    [Fact]
    public void A_Loan_Field_That_Does_Not_Parse_Hides_The_Engine_Errors_About_A_Placeholder_Plan_But_Not_Real_Ones()
    {
        var result = new LoanPrepaymentUseCase().Execute(Request([Item("4", "3000"), Item("0", "5")], term: "abc"));

        Assert.Equal(["term:notANumber", "prepayments[1].month:outOfRange"], Codes(result));
    }

    [Fact]
    public void Simple_Interest_Is_Still_Refused_For_A_List()
    {
        var request = Request([Item("4", "1000"), Item("7", "1000")]) with { InterestKind = "simple" };

        Assert.Contains(new LoanPrepaymentUseCase().Execute(request).Errors, e => e is { Field: "interestKind", Code: ValidationCodes.UnsupportedInterestKind });
    }
}
