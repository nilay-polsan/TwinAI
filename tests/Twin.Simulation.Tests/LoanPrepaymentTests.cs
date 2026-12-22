using Twin.Simulation;

namespace Twin.Simulation.Tests;

/// <summary>
/// Spec 0051. The reference values come from an independent Python Decimal script (no shared code with the engine) and, where the plan is round,
/// from hand work: an equal-principal loan of 12 000 TRY at 1 % over 12 months pays 1 000 principal a month, so 3 000 extra after month 4 leaves 5 000,
/// which is five more months with interest 150 (5 000 + 4 000 + 3 000 + 2 000 + 1 000 at 1 %) on top of 420 for the first four months.
/// </summary>
public class LoanPrepaymentTests
{
    private const decimal Near = 0.000000001m;

    private static LoanInput Annuity(decimal principal = 10_000m, decimal rate = 0.02m, int term = 12) =>
        new(principal, rate, RatePeriod.Monthly, term, RepaymentMethod.Annuity);

    private static LoanInput Equal(decimal principal = 12_000m, decimal rate = 0.01m, int term = 12) =>
        new(principal, rate, RatePeriod.Monthly, term, RepaymentMethod.EqualPrincipal);

    private static LoanInput Bullet(decimal principal = 10_000m, decimal rate = 0.02m, int term = 6) =>
        new(principal, rate, RatePeriod.Monthly, term, RepaymentMethod.Bullet);

    private static LoanPrepayment Ok(LoanInput input, int month, decimal extra, PrepaymentEffect effect)
    {
        var result = LoanEngine.Prepay(input, month, extra, effect);
        Assert.True(result.IsSuccess, "Expected success but got: " + string.Join(", ", result.Errors.Select(e => $"{e.Field}:{e.Code}")));
        return result.Value!;
    }

    private static string[] Codes(LoanInput input, int month, decimal extra, PrepaymentEffect effect) =>
        LoanEngine.Prepay(input, month, extra, effect).Errors.Select(e => $"{e.Field}:{e.Code}").OrderBy(x => x, StringComparer.Ordinal).ToArray();

    private static void AssertNear(decimal expected, decimal actual) =>
        Assert.True(Math.Abs(expected - actual) < Near, $"expected {expected} but got {actual}");

    // CB-1, CB-2, CB-3: annuity, 10 000 TRY, 2 % a month, 12 months, 2 000 extra at the end of month 3 (reference: Python Decimal).
    [Fact]
    public void Annuity_Shorten_Term_Keeps_The_Instalment_And_Ends_Two_Months_Early_With_A_Smaller_Last_One()
    {
        var plan = Ok(Annuity(), 3, 2_000m, PrepaymentEffect.ShortenTerm);

        Assert.Equal(10, plan.Rows.Count);
        Assert.Equal(2, plan.MonthsSaved);
        AssertNear(945.5959662295m, plan.Rows[0].InstallmentTry);
        AssertNear(945.5959662295m, plan.Rows[3].InstallmentTry);
        AssertNear(945.5959662295m, plan.Rows[8].InstallmentTry);
        AssertNear(484.1568221878m, plan.Rows[^1].InstallmentTry);
        Assert.Equal(0m, plan.Rows[^1].RemainingTry);
        AssertNear(994.5205182534m, plan.TotalInterestTry);
        AssertNear(1347.1515947542m, plan.OriginalTotalInterestTry);
        AssertNear(352.6310765007m, plan.InterestDifferenceTry);
        AssertNear(10_994.5205182534m, plan.TotalPaymentTry);
    }

    [Fact]
    public void The_Month_Of_The_Extra_Payment_Shows_It_Apart_From_The_Instalment_And_The_Balance_After_It()
    {
        var plan = Ok(Annuity(), 3, 2_000m, PrepaymentEffect.ShortenTerm);

        var row = plan.Rows[2];
        Assert.Equal(3, row.Month);
        Assert.Equal(2_000m, row.ExtraPaymentTry);
        AssertNear(945.5959662295m, row.InstallmentTry);
        AssertNear(5_718.1781049512m, row.RemainingTry);
        Assert.All(plan.Rows.Where(r => r.Month != 3), r => Assert.Equal(0m, r.ExtraPaymentTry));
    }

    [Fact]
    public void Annuity_Lower_Instalment_Keeps_The_Term_And_Recomputes_The_Rest_On_The_New_Balance()
    {
        var plan = Ok(Annuity(), 3, 2_000m, PrepaymentEffect.LowerInstallment);

        Assert.Equal(12, plan.Rows.Count);
        Assert.Equal(0, plan.MonthsSaved);
        AssertNear(945.5959662295m, plan.Rows[2].InstallmentTry);
        AssertNear(700.5650914890m, plan.Rows[3].InstallmentTry);
        AssertNear(700.5650914890m, plan.Rows[10].InstallmentTry);
        Assert.Equal(0m, plan.Rows[^1].RemainingTry);
        AssertNear(1141.8737220898m, plan.TotalInterestTry);
        AssertNear(205.2778726643m, plan.InterestDifferenceTry);
        AssertNear(11_141.8737220898m, plan.TotalPaymentTry);
    }

    // Equal principal: round numbers, worked by hand (see the class comment).
    [Fact]
    public void Equal_Principal_Shorten_Term_Keeps_The_Principal_Share_And_Pays_Off_In_Five_More_Months()
    {
        var plan = Ok(Equal(), 4, 3_000m, PrepaymentEffect.ShortenTerm);

        Assert.Equal(9, plan.Rows.Count);
        Assert.Equal(3, plan.MonthsSaved);
        Assert.Equal(1_000m, plan.Rows[4].PrincipalTry);
        Assert.Equal(1_010m, plan.Rows[^1].InstallmentTry);
        Assert.Equal(570m, plan.TotalInterestTry);
        Assert.Equal(780m, plan.OriginalTotalInterestTry);
        Assert.Equal(210m, plan.InterestDifferenceTry);
        Assert.Equal(12_570m, plan.TotalPaymentTry);
        Assert.Equal(0m, plan.Rows[^1].RemainingTry);
    }

    [Fact]
    public void Equal_Principal_Lower_Instalment_Spreads_The_New_Balance_Over_The_Remaining_Months()
    {
        var plan = Ok(Equal(), 4, 3_000m, PrepaymentEffect.LowerInstallment);

        Assert.Equal(12, plan.Rows.Count);
        Assert.Equal(625m, plan.Rows[4].PrincipalTry);
        Assert.Equal(631.25m, plan.Rows[^1].InstallmentTry);
        Assert.Equal(645m, plan.TotalInterestTry);
        Assert.Equal(135m, plan.InterestDifferenceTry);
        Assert.Equal(12_645m, plan.TotalPaymentTry);
    }

    // Bullet: only the balance moves, so interest drops and the last month pays less: 10 000 at 2 % over 6 months, 4 000 extra after month 2.
    [Fact]
    public void Bullet_Lower_Instalment_Cuts_The_Interest_And_The_Last_Payment()
    {
        var plan = Ok(Bullet(), 2, 4_000m, PrepaymentEffect.LowerInstallment);

        Assert.Equal(6, plan.Rows.Count);
        Assert.Equal(200m, plan.Rows[1].InstallmentTry);
        Assert.Equal(120m, plan.Rows[2].InstallmentTry);
        Assert.Equal(6_120m, plan.Rows[^1].InstallmentTry);
        Assert.Equal(880m, plan.TotalInterestTry);
        Assert.Equal(1_200m, plan.OriginalTotalInterestTry);
        Assert.Equal(320m, plan.InterestDifferenceTry);
        Assert.Equal(10_880m, plan.TotalPaymentTry);
    }

    [Fact]
    public void Bullet_Cannot_Shorten_Its_Term()
    {
        Assert.Equal(["effect:unsupportedEffect"], Codes(Bullet(), 2, 1_000m, PrepaymentEffect.ShortenTerm));
    }

    // Without interest: 12 000 over 12 months is 1 000 a month; 2 500 extra after month 3 leaves 6 500: shorten ends after month 10 with 500 last,
    // lower spreads 6 500 over 9 months (722.2222…).
    [Fact]
    public void Zero_Rate_Plans_Work_And_Differ_By_Nothing_In_Interest()
    {
        var shorten = Ok(Annuity(12_000m, 0m), 3, 2_500m, PrepaymentEffect.ShortenTerm);
        Assert.Equal(10, shorten.Rows.Count);
        Assert.Equal(500m, shorten.Rows[^1].InstallmentTry);
        Assert.Equal(0m, shorten.InterestDifferenceTry);
        Assert.Equal(12_000m, shorten.TotalPaymentTry);

        var lower = Ok(Annuity(12_000m, 0m), 3, 2_500m, PrepaymentEffect.LowerInstallment);
        Assert.Equal(12, lower.Rows.Count);
        AssertNear(722.2222222222m, lower.Rows[3].InstallmentTry);
        Assert.Equal(0m, lower.InterestDifferenceTry);
    }

    // CB-1: an extra payment that clears the balance closes the loan; no month follows. The balance has 28 decimals and a payment at most 6, so the
    // payment is typed as the screen shows the balance (2 decimals) or to the 6th decimal: both are within half a cent of it.
    [Theory]
    [InlineData(2)]
    [InlineData(6)]
    public void An_Extra_Payment_Typed_As_The_Balance_Closes_The_Loan(int decimals)
    {
        var balance = LoanEngine.Schedule(Annuity()).Value!.Rows[2].RemainingTry;

        foreach (var effect in new[] { PrepaymentEffect.ShortenTerm, PrepaymentEffect.LowerInstallment })
        {
            var plan = Ok(Annuity(), 3, Math.Round(balance, decimals), effect);

            Assert.Equal(3, plan.Rows.Count);
            Assert.Equal(9, plan.MonthsSaved);
            Assert.Equal(balance, plan.Rows[^1].ExtraPaymentTry);
            Assert.Equal(0m, plan.Rows[^1].RemainingTry);
            AssertNear(554.9660036397m, plan.TotalInterestTry);
            AssertNear(792.1855911144m, plan.InterestDifferenceTry);
            AssertNear(10_554.9660036397m, plan.TotalPaymentTry);
        }
    }

    // The half-cent edge from both sides: 0.004 under the balance closes the loan, 0.006 under it leaves a (tiny) balance and a last month; 0.004 over the
    // balance is accepted (and clears it), 0.006 over it is out of range.
    [Fact]
    public void Half_A_Cent_Decides_Whether_The_Loan_Closes_And_What_Is_Too_Much()
    {
        var balance = LoanEngine.Schedule(Annuity()).Value!.Rows[2].RemainingTry;

        Assert.Equal(3, Ok(Annuity(), 3, Math.Round(balance - 0.004m, 6), PrepaymentEffect.ShortenTerm).Rows.Count);
        Assert.Equal(4, Ok(Annuity(), 3, Math.Round(balance - 0.006m, 6), PrepaymentEffect.ShortenTerm).Rows.Count);
        Assert.Equal(3, Ok(Annuity(), 3, Math.Round(balance + 0.004m, 6), PrepaymentEffect.ShortenTerm).Rows.Count);
        Assert.Equal(["extraTry:outOfRange"], Codes(Annuity(), 3, Math.Round(balance + 0.006m, 6), PrepaymentEffect.ShortenTerm));
    }

    // CB-1: the months allowed are 1 to term - 1; both ends work.
    [Theory]
    [InlineData(1)]
    [InlineData(11)]
    public void The_First_And_The_Last_Allowed_Month_Work(int month)
    {
        foreach (var effect in new[] { PrepaymentEffect.ShortenTerm, PrepaymentEffect.LowerInstallment })
        {
            var plan = Ok(Annuity(), month, 100m, effect);

            Assert.Equal(month, plan.Rows.Single(r => r.ExtraPaymentTry == 100m).Month);
            Assert.Equal(0m, plan.Rows[^1].RemainingTry);
        }
    }

    // CB-3: every row of the new plan adds up: instalments + extra = principal + interest, and the balance falls row by row.
    [Theory]
    [InlineData(RepaymentMethod.Annuity, PrepaymentEffect.ShortenTerm)]
    [InlineData(RepaymentMethod.Annuity, PrepaymentEffect.LowerInstallment)]
    [InlineData(RepaymentMethod.EqualPrincipal, PrepaymentEffect.ShortenTerm)]
    [InlineData(RepaymentMethod.EqualPrincipal, PrepaymentEffect.LowerInstallment)]
    [InlineData(RepaymentMethod.Bullet, PrepaymentEffect.LowerInstallment)]
    public void The_New_Plan_Is_Consistent_Row_By_Row_And_Repays_The_Whole_Principal(RepaymentMethod method, PrepaymentEffect effect)
    {
        var input = new LoanInput(25_000m, 0.015m, RatePeriod.Monthly, 24, method);
        var plan = Ok(input, 7, 4_321.5m, effect);

        decimal paidPrincipal = 0m;
        var previous = 25_000m;
        foreach (var row in plan.Rows)
        {
            Assert.Equal(row.InterestTry + row.PrincipalTry, row.InstallmentTry);
            paidPrincipal += row.PrincipalTry + row.ExtraPaymentTry;
            Assert.True(row.RemainingTry <= previous);
            previous = row.RemainingTry;
        }

        AssertNear(25_000m, paidPrincipal);
        Assert.Equal(0m, plan.Rows[^1].RemainingTry);
        AssertNear(plan.Rows.Sum(r => r.InstallmentTry) + 4_321.5m, plan.TotalPaymentTry);
        AssertNear(plan.Rows.Sum(r => r.InterestTry), plan.TotalInterestTry);
        AssertNear(plan.OriginalTotalInterestTry - plan.TotalInterestTry, plan.InterestDifferenceTry);
    }

    // The months before the extra payment are the original plan, unchanged.
    [Fact]
    public void The_Months_Before_The_Extra_Payment_Are_The_Original_Plan()
    {
        var original = LoanEngine.Schedule(Annuity()).Value!;
        var plan = Ok(Annuity(), 5, 1_000m, PrepaymentEffect.LowerInstallment);

        for (var i = 0; i < 5; i++)
        {
            Assert.Equal(original.Rows[i].InstallmentTry, plan.Rows[i].InstallmentTry);
            Assert.Equal(original.Rows[i].InterestTry, plan.Rows[i].InterestTry);
            Assert.Equal(original.Rows[i].PrincipalTry, plan.Rows[i].PrincipalTry);
        }

        Assert.Equal(original.MonthlyRate, plan.MonthlyRate);
        Assert.Equal(original.TotalInterestTry, plan.OriginalTotalInterestTry);
    }

    // CB-4: every rule, all at once, no silent fix.
    [Fact]
    public void Validation_Reports_Every_Problem_At_Once()
    {
        Assert.Equal(["extraMonth:outOfRange", "extraTry:outOfRange"], Codes(Annuity(), 12, 0m, PrepaymentEffect.ShortenTerm));
        Assert.Equal(["extraMonth:outOfRange", "extraTry:outOfRange"], Codes(Annuity(), 0, -5m, PrepaymentEffect.LowerInstallment));
        Assert.Equal(["extraTry:tooManyDecimals"], Codes(Annuity(), 3, 100.1234567m, PrepaymentEffect.ShortenTerm));
        Assert.Equal(["effect:unknownEffect"], Codes(Annuity(), 3, 100m, (PrepaymentEffect)99));
        Assert.Equal(["principal:outOfRange", "rate:outOfRange", "term:outOfRange"],
            Codes(new LoanInput(0m, 2m, RatePeriod.Monthly, 0, RepaymentMethod.Annuity), 3, 100m, PrepaymentEffect.ShortenTerm)
                .Where(c => !c.StartsWith("extra", StringComparison.Ordinal)).ToArray());
    }

    [Fact]
    public void A_One_Month_Loan_Has_No_Month_For_An_Extra_Payment()
    {
        Assert.Equal(["extraMonth:outOfRange"], Codes(Annuity(term: 1), 1, 100m, PrepaymentEffect.LowerInstallment));
    }

    [Fact]
    public void A_Result_That_Does_Not_Fit_A_Decimal_Is_A_Failure_Not_A_Crash()
    {
        var huge = new LoanInput(LoanEngine.MaxPrincipalTry, 1m, RatePeriod.Monthly, 360, RepaymentMethod.Annuity);

        Assert.Equal(["result:resultTooLarge"], Codes(huge, 3, 1m, PrepaymentEffect.LowerInstallment));
    }

    [Fact]
    public void The_Same_Input_Gives_The_Same_Plan()
    {
        var a = Ok(Annuity(), 3, 2_000m, PrepaymentEffect.ShortenTerm);
        var b = Ok(Annuity(), 3, 2_000m, PrepaymentEffect.ShortenTerm);

        Assert.Equal(a.Rows, b.Rows);
        Assert.Equal(a.TotalInterestTry, b.TotalInterestTry);
    }

    [Fact]
    public void A_Yearly_Rate_Is_Nominal_As_In_The_Schedule()
    {
        var yearly = new LoanInput(10_000m, 0.24m, RatePeriod.Annual, 12, RepaymentMethod.Annuity);

        var plan = Ok(yearly, 3, 2_000m, PrepaymentEffect.ShortenTerm);

        Assert.Equal(0.02m, plan.MonthlyRate);
        AssertNear(994.5205182534m, plan.TotalInterestTry);
    }
}
