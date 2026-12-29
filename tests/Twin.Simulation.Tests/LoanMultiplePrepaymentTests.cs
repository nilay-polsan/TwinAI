using Twin.Simulation;

namespace Twin.Simulation.Tests;

/// <summary>
/// Spec 0083 (BR-20). Every figure comes from an independent forward-pass Python Decimal script (no shared code with the engine; recorded in specs/plans/0083-plan.md),
/// or from hand work: an equal-principal loan of 12 000 TRY at 1 % over 12 months pays 1 000 principal a month, 3 000 extra after month 4 and 2 000 after month 7
/// (shorten) leave 5 000 and then 0: interest 120 + 110 + 100 + 90 + 50 + 40 + 30 = 540.
/// </summary>
public class LoanMultiplePrepaymentTests
{
    private const decimal Near = 0.000000001m;

    private static LoanInput Annuity(decimal principal = 10_000m, decimal rate = 0.02m, int term = 12) =>
        new(principal, rate, RatePeriod.Monthly, term, RepaymentMethod.Annuity);

    private static LoanInput Equal(decimal principal = 12_000m, decimal rate = 0.01m, int term = 12) =>
        new(principal, rate, RatePeriod.Monthly, term, RepaymentMethod.EqualPrincipal);

    private static LoanInput Bullet(decimal principal = 10_000m, decimal rate = 0.02m, int term = 6) =>
        new(principal, rate, RatePeriod.Monthly, term, RepaymentMethod.Bullet);

    private static ExtraPayment[] Extras(params (int Month, decimal Amount)[] items) => [.. items.Select(i => new ExtraPayment(i.Month, i.Amount))];

    private static LoanPrepayment Ok(LoanInput input, ExtraPayment[] extras, PrepaymentEffect effect)
    {
        var result = LoanEngine.Prepay(input, extras, effect);
        Assert.True(result.IsSuccess, "Expected success but got: " + string.Join(", ", result.Errors.Select(e => $"{e.Field}:{e.Code}")));
        return result.Value!;
    }

    private static string[] Codes(LoanInput input, ExtraPayment[] extras, PrepaymentEffect effect) =>
        [.. LoanEngine.Prepay(input, extras, effect).Errors.Select(e => $"{e.Field}:{e.Code}")];

    private static void AssertNear(decimal expected, decimal actual) =>
        Assert.True(Math.Abs(expected - actual) < Near, $"expected {expected} but got {actual}");

    // CB-1, CB-3: annuity 10 000 TRY, 2 % a month, 12 months, 2 000 after month 3 and 1 500 after month 6, the instalment kept (reference: Python Decimal).
    [Fact]
    public void Annuity_Shorten_Term_Keeps_The_Instalment_Through_Both_Payments_And_Ends_Four_Months_Early()
    {
        var plan = Ok(Annuity(), Extras((3, 2_000m), (6, 1_500m)), PrepaymentEffect.ShortenTerm);

        Assert.Equal(8, plan.Rows.Count);
        Assert.Equal(4, plan.MonthsSaved);
        AssertNear(945.5959662295m, plan.Rows[6].InstallmentTry);
        AssertNear(777.4072577923m, plan.Rows[^1].InstallmentTry);
        Assert.Equal(0m, plan.Rows[^1].RemainingTry);
        AssertNear(5_718.1781049512m, plan.Rows[2].RemainingTry);
        AssertNear(1_674.2744553502m, plan.Rows[5].RemainingTry);
        AssertNear(762.1639782277m, plan.Rows[6].RemainingTry);
        AssertNear(896.5790213989m, plan.TotalInterestTry);
        AssertNear(10_896.5790213989m, plan.TotalPaymentTry);
        AssertNear(1_347.1515947542m, plan.OriginalTotalInterestTry);
        AssertNear(11_347.1515947542m, plan.OriginalTotalPaymentTry);
        AssertNear(450.5725733553m, plan.InterestDifferenceTry);
    }

    [Fact]
    public void Each_Payment_Shows_On_Its_Own_Month_And_The_Other_Months_Show_None()
    {
        var plan = Ok(Annuity(), Extras((3, 2_000m), (6, 1_500m)), PrepaymentEffect.ShortenTerm);

        Assert.Equal(2_000m, plan.Rows[2].ExtraPaymentTry);
        Assert.Equal(1_500m, plan.Rows[5].ExtraPaymentTry);
        Assert.Equal(2, plan.Rows.Count(r => r.ExtraPaymentTry != 0m));
    }

    [Fact]
    public void Annuity_Lower_Instalment_Works_The_Rest_Out_Again_After_Each_Payment()
    {
        var plan = Ok(Annuity(), Extras((3, 2_000m), (6, 1_500m), (9, 500m)), PrepaymentEffect.LowerInstallment);

        Assert.Equal(12, plan.Rows.Count);
        Assert.Equal(0, plan.MonthsSaved);
        AssertNear(945.5959662295m, plan.Rows[2].InstallmentTry);
        AssertNear(700.5650914890m, plan.Rows[3].InstallmentTry);
        AssertNear(700.5650914890m, plan.Rows[5].InstallmentTry);
        AssertNear(432.7763729862m, plan.Rows[6].InstallmentTry);
        AssertNear(432.7763729862m, plan.Rows[8].InstallmentTry);
        AssertNear(259.3990366903m, plan.Rows[9].InstallmentTry);
        AssertNear(259.3990366903m, plan.Rows[^1].InstallmentTry);
        AssertNear(2_424.1669444060m, plan.Rows[5].RemainingTry);
        AssertNear(748.0765428522m, plan.Rows[8].RemainingTry);
        Assert.Equal(0m, plan.Rows[^1].RemainingTry);
        AssertNear(1_015.0094021853m, plan.TotalInterestTry);
        AssertNear(11_015.0094021853m, plan.TotalPaymentTry);
        AssertNear(332.1421925689m, plan.InterestDifferenceTry);
    }

    [Fact]
    public void Equal_Principal_Shorten_Term_Matches_The_Hand_Work()
    {
        var plan = Ok(Equal(), Extras((4, 3_000m), (7, 2_000m)), PrepaymentEffect.ShortenTerm);

        Assert.Equal(7, plan.Rows.Count);
        Assert.Equal(5, plan.MonthsSaved);
        Assert.Equal(540m, plan.TotalInterestTry);
        Assert.Equal(12_540m, plan.TotalPaymentTry);
        Assert.Equal(780m, plan.OriginalTotalInterestTry);
        Assert.Equal(240m, plan.InterestDifferenceTry);
        Assert.Equal(5_000m, plan.Rows[3].RemainingTry);
        Assert.Equal(0m, plan.Rows[6].RemainingTry);
        Assert.Equal(1_030m, plan.Rows[6].InstallmentTry);
    }

    [Fact]
    public void Equal_Principal_Lower_Instalment_Spreads_The_Balance_Evenly_Over_The_Months_That_Are_Left_Each_Time()
    {
        var plan = Ok(Equal(), Extras((4, 3_000m), (7, 2_000m)), PrepaymentEffect.LowerInstallment);

        Assert.Equal(12, plan.Rows.Count);
        Assert.Equal(625m, plan.Rows[4].PrincipalTry);
        Assert.Equal(625m, plan.Rows[6].PrincipalTry);
        Assert.Equal(225m, plan.Rows[7].PrincipalTry);
        Assert.Equal(1_125m, plan.Rows[6].RemainingTry);
        Assert.Equal(585m, plan.TotalInterestTry);
        Assert.Equal(12_585m, plan.TotalPaymentTry);
        Assert.Equal(195m, plan.InterestDifferenceTry);
        Assert.Equal(227.25m, plan.Rows[^1].InstallmentTry);
    }

    [Fact]
    public void A_Bullet_Loan_Lowers_What_Is_Left_In_Two_Steps_And_Repays_It_In_The_Last_Month()
    {
        var plan = Ok(Bullet(), Extras((2, 1_000m), (4, 2_000m)), PrepaymentEffect.LowerInstallment);

        Assert.Equal(6, plan.Rows.Count);
        Assert.Equal(9_000m, plan.Rows[2].RemainingTry);
        Assert.Equal(7_000m, plan.Rows[3].RemainingTry);
        Assert.Equal(7_140m, plan.Rows[^1].InstallmentTry);
        Assert.Equal(1_040m, plan.TotalInterestTry);
        Assert.Equal(11_040m, plan.TotalPaymentTry);
        Assert.Equal(160m, plan.InterestDifferenceTry);
    }

    [Fact]
    public void Without_Interest_The_Payments_Just_Shorten_The_Loan()
    {
        var plan = Ok(Annuity(12_000m, 0m), Extras((3, 2_000m), (6, 2_000m)), PrepaymentEffect.ShortenTerm);

        Assert.Equal(8, plan.Rows.Count);
        Assert.Equal(4, plan.MonthsSaved);
        Assert.Equal(0m, plan.TotalInterestTry);
        Assert.Equal(12_000m, plan.TotalPaymentTry);
        Assert.Equal(0m, plan.InterestDifferenceTry);
    }

    [Fact]
    public void A_Payment_In_The_Month_Before_The_Last_Is_Allowed_And_One_That_Pays_The_Rest_Closes_The_Loan_There()
    {
        // Reference: after the 1 000 in month 10 the balance of month 11 is 422.1043738030, so 422.10 is within half a cent and clears it.
        var plan = Ok(Annuity(), Extras((10, 1_000m), (11, 422.10m)), PrepaymentEffect.LowerInstallment);

        Assert.Equal(11, plan.Rows.Count);
        Assert.Equal(1, plan.MonthsSaved);
        AssertNear(422.1043738030m, plan.Rows[^1].ExtraPaymentTry);
        Assert.Equal(0m, plan.Rows[^1].RemainingTry);
        AssertNear(1_308.6104973771m, plan.TotalInterestTry);
        AssertNear(11_308.6104973771m, plan.TotalPaymentTry);
        AssertNear(38.5410973770m, plan.InterestDifferenceTry);
    }

    // CB-2: the plan the earlier payments left decides what the later ones may be.
    [Fact]
    public void A_Payment_After_The_Loan_Was_Closed_Is_Out_Of_Range()
    {
        // 7 718.18 is within half a cent of the balance at the end of month 3 (7 718.1781049512): the loan closes there.
        Assert.Equal(["prepayments[1].month:outOfRange"], Codes(Annuity(), Extras((3, 7_718.18m), (5, 100m)), PrepaymentEffect.ShortenTerm));
    }

    [Fact]
    public void A_Month_Beyond_The_Shortened_End_Is_Out_Of_Range_But_The_Same_Month_Is_Fine_When_The_Term_Stays()
    {
        // 2 000 after month 3 under "shorten" ends the loan at month 10, so a payment at the end of month 10 leaves nothing to change.
        Assert.Equal(["prepayments[1].month:outOfRange"], Codes(Annuity(), Extras((3, 2_000m), (10, 50m)), PrepaymentEffect.ShortenTerm));
        Assert.True(LoanEngine.Prepay(Annuity(), Extras((3, 2_000m), (10, 50m)), PrepaymentEffect.LowerInstallment).IsSuccess);
        Assert.True(LoanEngine.Prepay(Annuity(), Extras((3, 2_000m), (9, 50m)), PrepaymentEffect.ShortenTerm).IsSuccess);
    }

    [Fact]
    public void The_Half_Cent_Rule_Holds_At_The_Second_Step()
    {
        // The balance at the end of month 6 before the second payment is 3 174.2744553502.
        Assert.Equal(["prepayments[1].amount:outOfRange"], Codes(Annuity(), Extras((3, 2_000m), (6, 3_174.28m)), PrepaymentEffect.ShortenTerm));
        Assert.Equal(["prepayments[1].amount:outOfRange"], Codes(Annuity(), Extras((3, 2_000m), (6, 3_174.2801m)), PrepaymentEffect.ShortenTerm));
        Assert.Equal(6, Ok(Annuity(), Extras((3, 2_000m), (6, 3_174.279m)), PrepaymentEffect.ShortenTerm).Rows.Count);
        Assert.Equal(6, Ok(Annuity(), Extras((3, 2_000m), (6, 3_174.27m)), PrepaymentEffect.ShortenTerm).Rows.Count);
        Assert.Equal(7, Ok(Annuity(), Extras((3, 2_000m), (6, 3_174.26m)), PrepaymentEffect.ShortenTerm).Rows.Count);
    }

    [Fact]
    public void Every_Malformed_Payment_Is_Reported_At_Once_By_Its_Place_In_The_List()
    {
        Assert.Equal(
            ["prepayments[0].month:outOfRange", "prepayments[0].amount:outOfRange", "prepayments[1].month:outOfRange", "prepayments[2].amount:tooManyDecimals"],
            Codes(Annuity(), Extras((0, 0m), (0, 500m), (4, 100.1234567m)), PrepaymentEffect.ShortenTerm));
        Assert.Equal(["prepayments[1].month:outOfRange"], Codes(Annuity(), Extras((5, 100m), (5, 100m)), PrepaymentEffect.ShortenTerm));
        Assert.Equal(["prepayments[1].month:outOfRange"], Codes(Annuity(), Extras((5, 100m), (4, 100m)), PrepaymentEffect.ShortenTerm));
        Assert.Equal(["prepayments[0].month:outOfRange", "prepayments[1].month:outOfRange"], Codes(Annuity(), Extras((12, 100m), (13, 100m)), PrepaymentEffect.ShortenTerm));
    }

    [Fact]
    public void The_Number_Of_Payments_Is_Limited()
    {
        Assert.Equal(["prepayments:outOfRange"], Codes(Annuity(), [], PrepaymentEffect.ShortenTerm));

        var sixty = Enumerable.Range(1, 60).Select(m => new ExtraPayment(m, 1m)).ToArray();
        var big = Annuity(1_000_000m, 0.02m, 120);
        Assert.Equal(["prepayments:outOfRange"], Codes(big, [.. Enumerable.Range(1, 61).Select(m => new ExtraPayment(m, 1m))], PrepaymentEffect.ShortenTerm));
        Assert.True(LoanEngine.Prepay(big, sixty, PrepaymentEffect.ShortenTerm).IsSuccess);
    }

    [Fact]
    public void The_Loan_And_The_Effect_Are_Judged_Together_With_The_Payments()
    {
        Assert.Equal(["effect:unsupportedEffect"], Codes(Bullet(), Extras((2, 100m), (3, 100m)), PrepaymentEffect.ShortenTerm));
        Assert.Equal(["effect:unknownEffect"], Codes(Annuity(), Extras((2, 100m), (3, 100m)), (PrepaymentEffect)99));
        Assert.Equal(["interestKind:unsupportedInterestKind"], Codes(Annuity() with { Kind = InterestKind.Simple }, Extras((2, 100m), (3, 100m)), PrepaymentEffect.ShortenTerm));
        Assert.Equal(["term:outOfRange"], Codes(Annuity(term: 0), Extras((2, 100m), (3, 100m)), PrepaymentEffect.ShortenTerm));
    }

    [Fact]
    public void A_Result_That_Does_Not_Fit_A_Decimal_Is_Reported_Not_Thrown()
    {
        var input = new LoanInput(1_000_000_000_000m, LoanEngine.MaxRate, RatePeriod.Monthly, 360, RepaymentMethod.Annuity);
        var result = LoanEngine.Prepay(input, Extras((1, 1m), (2, 1m)), PrepaymentEffect.LowerInstallment);

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, e => e.Code == ValidationCodes.ResultTooLarge);
    }

    // PB-1: one payment through the list is the one payment of spec 0051, figure for figure.
    [Theory]
    [InlineData(RepaymentMethod.Annuity, PrepaymentEffect.ShortenTerm)]
    [InlineData(RepaymentMethod.Annuity, PrepaymentEffect.LowerInstallment)]
    [InlineData(RepaymentMethod.EqualPrincipal, PrepaymentEffect.ShortenTerm)]
    [InlineData(RepaymentMethod.EqualPrincipal, PrepaymentEffect.LowerInstallment)]
    [InlineData(RepaymentMethod.Bullet, PrepaymentEffect.LowerInstallment)]
    public void One_Payment_In_A_List_Equals_The_Single_Payment_Overload_Bit_For_Bit(RepaymentMethod method, PrepaymentEffect effect)
    {
        var input = new LoanInput(12_345.67m, 0.0237m, RatePeriod.Monthly, 37, method);

        var single = LoanEngine.Prepay(input, 11, 3_210.12m, effect).Value!;
        var listed = LoanEngine.Prepay(input, Extras((11, 3_210.12m)), effect).Value!;

        Assert.Equal(single.Rows, listed.Rows);
        Assert.Equal((single.MonthlyRate, single.MonthsSaved, single.TotalInterestTry, single.TotalPaymentTry, single.OriginalTotalInterestTry, single.OriginalTotalPaymentTry, single.InterestDifferenceTry),
            (listed.MonthlyRate, listed.MonthsSaved, listed.TotalInterestTry, listed.TotalPaymentTry, listed.OriginalTotalInterestTry, listed.OriginalTotalPaymentTry, listed.InterestDifferenceTry));
        Assert.Equal(single.Rows.Select(r => r.RemainingTry.ToString(System.Globalization.CultureInfo.InvariantCulture)), listed.Rows.Select(r => r.RemainingTry.ToString(System.Globalization.CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void The_Single_Payment_Overload_Still_Names_The_Old_Fields()
    {
        var codes = LoanEngine.Prepay(Annuity(), 12, 0m, PrepaymentEffect.ShortenTerm).Errors.Select(e => $"{e.Field}:{e.Code}").ToArray();

        Assert.Equal(["extraMonth:outOfRange", "extraTry:outOfRange"], codes);
    }

    // The consistency property of the single case, for many: row by row, and the principal adds up to the loan.
    [Theory]
    [InlineData(RepaymentMethod.Annuity, PrepaymentEffect.ShortenTerm)]
    [InlineData(RepaymentMethod.Annuity, PrepaymentEffect.LowerInstallment)]
    [InlineData(RepaymentMethod.EqualPrincipal, PrepaymentEffect.ShortenTerm)]
    [InlineData(RepaymentMethod.EqualPrincipal, PrepaymentEffect.LowerInstallment)]
    [InlineData(RepaymentMethod.Bullet, PrepaymentEffect.LowerInstallment)]
    public void The_Plan_Is_Consistent_Row_By_Row_With_Several_Payments(RepaymentMethod method, PrepaymentEffect effect)
    {
        var input = new LoanInput(50_000m, 0.015m, RatePeriod.Monthly, 48, method);
        var plan = Ok(input, Extras((6, 4_000m), (12, 2_500m), (20, 6_000m), (30, 1_000m)), effect);

        var previous = 50_000m;
        foreach (var row in plan.Rows)
        {
            AssertNear(row.InterestTry + row.PrincipalTry, row.InstallmentTry);
            AssertNear(previous - row.PrincipalTry - row.ExtraPaymentTry, row.RemainingTry);
            previous = row.RemainingTry;
        }

        Assert.Equal(0m, plan.Rows[^1].RemainingTry);
        AssertNear(50_000m, plan.Rows.Sum(r => r.PrincipalTry) + plan.Rows.Sum(r => r.ExtraPaymentTry));
        AssertNear(plan.TotalInterestTry + 50_000m, plan.TotalPaymentTry);
        Assert.Equal(4, plan.Rows.Count(r => r.ExtraPaymentTry != 0m));
    }
}
