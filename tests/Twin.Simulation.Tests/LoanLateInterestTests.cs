using Twin.Simulation;

namespace Twin.Simulation.Tests;

/// <summary>
/// Spec 0052 (BR-14): the optional late interest of the aging. Reference values were worked out independently of the engine (Python Decimal, same
/// rules: unpaid part x monthly late rate x months late, simple interest), on plans with round instalments where possible.
/// </summary>
public class LoanLateInterestTests
{
    private static readonly LateInterestRate ThreePercentMonthly = new(0.03m, RatePeriod.Monthly);

    // 12 000 TRY, no interest, 12 months: 1 000 a month.
    private static LoanInput ZeroRate(int term = 12, decimal principal = 12_000m) =>
        new(principal, 0m, RatePeriod.Monthly, term, RepaymentMethod.Annuity);

    private static LoanAging Ok(LoanInput input, int asOfMonth, decimal paid, LateInterestRate? late)
    {
        var result = LoanEngine.Aging(input, asOfMonth, paid, late);
        Assert.True(result.IsSuccess, "Expected success but got: " + string.Join(", ", result.Errors.Select(e => $"{e.Field}:{e.Code}")));
        return result.Value!;
    }

    private static string[] Codes(LoanInput input, int asOfMonth, decimal paid, LateInterestRate? late) =>
        LoanEngine.Aging(input, asOfMonth, paid, late).Errors.Select(e => $"{e.Field}:{e.Code}").OrderBy(x => x, StringComparer.Ordinal).ToArray();

    private static decimal? Interest(LoanAging aging, AgingBand band) => aging.Buckets.Single(b => b.Band == band).LateInterestTry;

    // CB-1: no late rate, no late interest anywhere (null, not zero), and the rest of the result is what it always was.
    [Fact]
    public void Without_A_Late_Rate_No_Late_Interest_Is_Reported_And_The_Rest_Is_Unchanged()
    {
        var plain = Ok(ZeroRate(), 6, 2_500m, null);
        var withRate = Ok(ZeroRate(), 6, 2_500m, ThreePercentMonthly);

        Assert.All(plain.Buckets, b => Assert.Null(b.LateInterestTry));
        Assert.Null(plain.TotalLateInterestTry);
        Assert.Null(plain.TotalDueWithLateInterestTry);
        Assert.Equal(plain.Buckets.Select(b => (b.Band, b.OverdueTry, b.InstallmentCount)), withRate.Buckets.Select(b => (b.Band, b.OverdueTry, b.InstallmentCount)));
        Assert.Equal((plain.TotalOverdueTry, plain.NotYetDueTry, plain.RemainingPrincipalTry), (withRate.TotalOverdueTry, withRate.NotYetDueTry, withRate.RemainingPrincipalTry));
    }

    // CB-2: nothing paid, month 6, 3 % a month. Months 1..6 are 5..0 months late, 1 000 each: 1 000 x 0.03 x months late.
    // Over 90 = months 1 and 2 (5 and 4 months): 150 + 120; 61-90 = month 3: 90; 31-60 = month 4: 60; 1-30 = month 5: 30; current: 0. Total 450.
    [Fact]
    public void Each_Overdue_Instalment_Runs_Up_Its_Unpaid_Part_Times_The_Rate_Times_The_Months_Late()
    {
        var aging = Ok(ZeroRate(), 6, 0m, ThreePercentMonthly);

        Assert.Equal(0m, Interest(aging, AgingBand.Current));
        Assert.Equal(30m, Interest(aging, AgingBand.Days1To30));
        Assert.Equal(60m, Interest(aging, AgingBand.Days31To60));
        Assert.Equal(90m, Interest(aging, AgingBand.Days61To90));
        Assert.Equal(270m, Interest(aging, AgingBand.Over90));
        Assert.Equal(450m, aging.TotalLateInterestTry);
        Assert.Equal(6_000m, aging.TotalOverdueTry);
        Assert.Equal(6_450m, aging.TotalDueWithLateInterestTry);
    }

    // CB-2: a yearly late rate is nominal, a twelfth a month: 36 % a year is the 3 % a month above.
    [Fact]
    public void A_Yearly_Late_Rate_Is_A_Twelfth_A_Month()
    {
        var yearly = Ok(ZeroRate(), 6, 0m, new LateInterestRate(0.36m, RatePeriod.Annual));
        var monthly = Ok(ZeroRate(), 6, 0m, ThreePercentMonthly);

        Assert.Equal(monthly.TotalLateInterestTry, yearly.TotalLateInterestTry);
        Assert.Equal(450m, yearly.TotalLateInterestTry);
    }

    // Only the unpaid part runs up interest: 2 500 paid covers months 1, 2 and half of 3 (500 left, 3 months late), then months 4, 5, 6 in full.
    // 500 x 0.03 x 3 = 45 (61-90), 1 000 x 0.03 x 2 = 60 (31-60), 1 000 x 0.03 x 1 = 30 (1-30), month 6 current: 0. Total 135.
    [Fact]
    public void Only_The_Unpaid_Part_Of_A_Part_Paid_Instalment_Runs_Up_Interest()
    {
        var aging = Ok(ZeroRate(), 6, 2_500m, ThreePercentMonthly);

        Assert.Equal(0m, Interest(aging, AgingBand.Over90));
        Assert.Equal(45m, Interest(aging, AgingBand.Days61To90));
        Assert.Equal(60m, Interest(aging, AgingBand.Days31To60));
        Assert.Equal(30m, Interest(aging, AgingBand.Days1To30));
        Assert.Equal(0m, Interest(aging, AgingBand.Current));
        Assert.Equal(135m, aging.TotalLateInterestTry);
        Assert.Equal(3_500m, aging.TotalOverdueTry);
        Assert.Equal(3_635m, aging.TotalDueWithLateInterestTry);
    }

    // Bullet 10 000 at 2 % over 3 months: 200, 200, 10 200; month 3, nothing paid, 1 % late: 200 x 0.01 x 2 = 4 (31-60), 200 x 0.01 x 1 = 2 (1-30), month 3 current.
    [Fact]
    public void A_Bullet_Loan_Ages_Its_Interest_Only_Instalments()
    {
        var bullet = new LoanInput(10_000m, 0.02m, RatePeriod.Monthly, 3, RepaymentMethod.Bullet);

        var aging = Ok(bullet, 3, 0m, new LateInterestRate(0.01m, RatePeriod.Monthly));

        Assert.Equal(4m, Interest(aging, AgingBand.Days31To60));
        Assert.Equal(2m, Interest(aging, AgingBand.Days1To30));
        Assert.Equal(0m, Interest(aging, AgingBand.Current));
        Assert.Equal(6m, aging.TotalLateInterestTry);
        Assert.Equal(10_600m, aging.TotalOverdueTry);
    }

    // Annuity 10 000 at 2 % over 12 months: instalment 945.5959662295148527..., month 6, nothing paid, 3 % late: instalment x 0.03 x (5+4+3+2+1+0) = 425.5181848032816837...
    // (Python Decimal, 50 digits). The engine builds the power in 28 digits, so the match is to 1e-9.
    [Fact]
    public void An_Annuity_With_A_Repeating_Instalment_Matches_The_Independent_Figure()
    {
        var annuity = new LoanInput(10_000m, 0.02m, RatePeriod.Monthly, 12, RepaymentMethod.Annuity);

        var aging = Ok(annuity, 6, 0m, ThreePercentMonthly);

        Assert.InRange(aging.TotalLateInterestTry!.Value, 425.5181848032816837m - 1e-9m, 425.5181848032816837m + 1e-9m);
        Assert.InRange(Interest(aging, AgingBand.Over90)!.Value, 255.3109108819690102m - 1e-9m, 255.3109108819690102m + 1e-9m);
        Assert.Equal(aging.TotalOverdueTry + aging.TotalLateInterestTry, aging.TotalDueWithLateInterestTry);
    }

    // Equal principal 12 000 at 1 % over 12 months, month 12, 5 000 paid, 0.5 % late: bands 1-30 5.1, 31-60 10.3, 61-90 15.6, over 90 97.1, total 128.1 (Python Decimal).
    [Fact]
    public void An_Equal_Principal_Plan_With_A_Part_Payment_Matches_The_Independent_Figure()
    {
        var equal = new LoanInput(12_000m, 0.01m, RatePeriod.Monthly, 12, RepaymentMethod.EqualPrincipal);

        var aging = Ok(equal, 12, 5_000m, new LateInterestRate(0.005m, RatePeriod.Monthly));

        Assert.Equal(0m, Interest(aging, AgingBand.Current));
        Assert.Equal(5.1m, Interest(aging, AgingBand.Days1To30));
        Assert.Equal(10.3m, Interest(aging, AgingBand.Days31To60));
        Assert.Equal(15.6m, Interest(aging, AgingBand.Days61To90));
        Assert.Equal(97.1m, Interest(aging, AgingBand.Over90));
        Assert.Equal(128.1m, aging.TotalLateInterestTry);
    }

    // CB-3: a zero rate is valid: the fields are there and every one is zero (not absent).
    [Fact]
    public void A_Zero_Late_Rate_Is_Valid_And_Reports_Zero_Everywhere()
    {
        var aging = Ok(ZeroRate(), 6, 0m, new LateInterestRate(0m, RatePeriod.Monthly));

        Assert.All(aging.Buckets, b => Assert.Equal(0m, b.LateInterestTry));
        Assert.Equal(0m, aging.TotalLateInterestTry);
        Assert.Equal(aging.TotalOverdueTry, aging.TotalDueWithLateInterestTry);
    }

    // The current band is 0 days late and carries none; with "today" at month 0 nothing is due at all.
    [Fact]
    public void Nothing_Due_Means_No_Interest_And_The_Current_Band_Carries_None()
    {
        var atStart = Ok(ZeroRate(), 0, 0m, ThreePercentMonthly);
        var fullyPaid = Ok(ZeroRate(), 12, 12_000m, ThreePercentMonthly);

        Assert.Equal(0m, atStart.TotalLateInterestTry);
        Assert.Equal(0m, fullyPaid.TotalLateInterestTry);
        Assert.Equal(0m, Interest(Ok(ZeroRate(), 6, 5_000m, ThreePercentMonthly), AgingBand.Current));
    }

    // CB-2 (spec 0047): the half cent forgiven runs up no interest. Paid 2 999.996 leaves 0.004 short of month 3: forgiven, so months 4, 5, 6 only:
    // 1 000 x 0.03 x (2 + 1 + 0) = 90. A shortfall of exactly 0.005 shows, with its own interest 0.005 x 0.03 x 3 = 0.00045.
    [Fact]
    public void The_Forgiven_Half_Cent_Runs_Up_No_Interest_And_A_Shortfall_Of_Exactly_Half_A_Cent_Does()
    {
        var forgiven = Ok(ZeroRate(), 6, 2_999.996m, ThreePercentMonthly);
        var shown = Ok(ZeroRate(), 6, 2_999.995m, ThreePercentMonthly);

        Assert.Equal(90m, forgiven.TotalLateInterestTry);
        Assert.Equal(90.00045m, shown.TotalLateInterestTry);
    }

    // CB-4: the rate is a ratio of 0..1 with at most 6 decimals, the period must be defined; the edges themselves are fine.
    [Theory]
    [InlineData("-0.01", "lateRate:outOfRange")]
    [InlineData("1.01", "lateRate:outOfRange")]
    public void A_Late_Rate_Outside_Zero_To_One_Is_Refused(string rate, string expected)
    {
        var late = new LateInterestRate(decimal.Parse(rate, System.Globalization.CultureInfo.InvariantCulture), RatePeriod.Monthly);

        Assert.Equal([expected], Codes(ZeroRate(), 6, 0m, late));
    }

    [Fact]
    public void A_Late_Rate_With_More_Than_Six_Decimals_Is_Refused()
    {
        Assert.Equal(["lateRate:tooManyDecimals"], Codes(ZeroRate(), 6, 0m, new LateInterestRate(0.1234567m, RatePeriod.Monthly)));
    }

    [Fact]
    public void An_Undefined_Late_Rate_Period_Is_Refused()
    {
        Assert.Equal(["lateRatePeriod:outOfRange"], Codes(ZeroRate(), 6, 0m, new LateInterestRate(0.03m, (RatePeriod)7)));
    }

    [Fact]
    public void The_Edges_Zero_And_One_Are_Accepted()
    {
        Assert.True(LoanEngine.Aging(ZeroRate(), 6, 0m, new LateInterestRate(0m, RatePeriod.Monthly)).IsSuccess);
        Assert.True(LoanEngine.Aging(ZeroRate(), 6, 0m, new LateInterestRate(1m, RatePeriod.Monthly)).IsSuccess);
        Assert.True(LoanEngine.Aging(ZeroRate(), 6, 0m, new LateInterestRate(0.123456m, RatePeriod.Annual)).IsSuccess);
    }

    // All errors at once: a bad late rate is reported next to a bad principal, a bad month and a bad payment, none of them swallowed.
    [Fact]
    public void Every_Error_Is_Reported_Together()
    {
        var input = new LoanInput(0m, 0m, RatePeriod.Monthly, 12, RepaymentMethod.Annuity);

        Assert.Equal(
            ["asOfMonth:outOfRange", "lateRate:outOfRange", "lateRatePeriod:outOfRange", "paidTry:outOfRange", "principal:outOfRange"],
            Codes(input, -1, -1m, new LateInterestRate(2m, (RatePeriod)9)));
    }

    // BR-5: the same input is the same output.
    [Fact]
    public void The_Same_Input_Gives_The_Same_Result()
    {
        var annuity = new LoanInput(10_000m, 0.02m, RatePeriod.Monthly, 12, RepaymentMethod.Annuity);

        var first = Ok(annuity, 9, 1_234.56m, ThreePercentMonthly);
        var second = Ok(annuity, 9, 1_234.56m, ThreePercentMonthly);

        Assert.Equal(first.TotalLateInterestTry, second.TotalLateInterestTry);
        Assert.Equal(first.Buckets.Select(b => b.LateInterestTry), second.Buckets.Select(b => b.LateInterestTry));
    }
}
