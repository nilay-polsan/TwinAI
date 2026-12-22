using Twin.Simulation;

namespace Twin.Simulation.Tests;

/// <summary>
/// Spec 0053: the effective yearly rate and the yearly summary of a schedule. Reference values were worked out independently of the engine
/// (Python Decimal, 60 digits): 1.02^12 - 1 = 0.268241794562545318301696 and the yearly sums of the rows.
/// </summary>
public class LoanYearlyTests
{
    private static LoanInput Input(decimal principal = 10_000m, decimal rate = 0.02m, RatePeriod period = RatePeriod.Monthly, int term = 12, RepaymentMethod method = RepaymentMethod.Annuity) =>
        new(principal, rate, period, term, method);

    private static LoanSchedule Ok(LoanInput input)
    {
        var result = LoanEngine.Schedule(input);
        Assert.True(result.IsSuccess, "Expected success but got: " + string.Join(", ", result.Errors.Select(e => $"{e.Field}:{e.Code}")));
        return result.Value!;
    }

    /// <summary>A decimal carries 28 digits, so sums built in a different order differ by about 1e-24; judged to a billionth of a lira, far below the cent shown.</summary>
    private static void AssertSame(decimal expected, decimal actual) => Assert.InRange(Math.Abs(expected - actual), 0m, 0.000000001m);

    // CB-1, CB-2: (1 + monthly rate)^12 - 1, built by twelve decimal multiplications. 1.02^12 has 24 decimals, so it is exact in a decimal.
    [Fact]
    public void Two_Percent_A_Month_Is_An_Effective_26_82_Percent_A_Year()
    {
        Assert.Equal(0.268241794562545318301696m, Ok(Input()).EffectiveAnnualRate);
    }

    [Fact]
    public void One_Percent_A_Month_Is_An_Effective_12_68_Percent_A_Year()
    {
        Assert.Equal(0.126825030131969720661201m, Ok(Input(rate: 0.01m)).EffectiveAnnualRate);
    }

    // CB-2: a nominal yearly 24 % is 2 % a month (BR-11), so it has the same effective rate as 2 % a month.
    [Fact]
    public void A_Nominal_Yearly_Rate_Gives_The_Effective_Rate_Of_Its_Monthly_Twelfth()
    {
        Assert.Equal(Ok(Input()).EffectiveAnnualRate, Ok(Input(rate: 0.24m, period: RatePeriod.Annual)).EffectiveAnnualRate);
    }

    [Fact]
    public void No_Interest_Is_No_Effective_Rate()
    {
        Assert.Equal(0m, Ok(Input(rate: 0m)).EffectiveAnnualRate);
    }

    // The highest rate the engine accepts (100 % a month) doubles twelve times: 2^12 - 1 = 4095, far inside a decimal.
    [Fact]
    public void The_Highest_Accepted_Rate_Does_Not_Overflow()
    {
        Assert.Equal(4095m, Ok(Input(rate: 1m, term: 1)).EffectiveAnnualRate);
    }

    // CB-3: one year, twelve months: a single block holding the whole plan.
    [Fact]
    public void A_Twelve_Month_Plan_Has_One_Year_That_Holds_The_Whole_Plan()
    {
        var schedule = Ok(Input());

        var year = Assert.Single(schedule.Yearly);
        Assert.Equal(1, year.Year);
        Assert.Equal(12, year.Months);
        AssertSame(1347.15159475417818m, year.InterestTry);
        AssertSame(10_000m, year.PrincipalTry);
        AssertSame(11_347.15159475417749m, year.PaymentTry);
        Assert.Equal(0m, year.EndingBalanceTry);
    }

    // CB-3: 30 months of equal principal (a third of a year is a ten-thousandth): 12 + 12 + 6 months.
    [Fact]
    public void A_Thirty_Month_Plan_Is_Two_Whole_Years_And_A_Half_Year()
    {
        var schedule = Ok(Input(term: 30, method: RepaymentMethod.EqualPrincipal));

        Assert.Equal([1, 2, 3], schedule.Yearly.Select(y => y.Year));
        Assert.Equal([12, 12, 6], schedule.Yearly.Select(y => y.Months));
        AssertSame(1960m, schedule.Yearly[0].InterestTry);
        AssertSame(1000m, schedule.Yearly[1].InterestTry);
        AssertSame(140m, schedule.Yearly[2].InterestTry);
        AssertSame(4000m, schedule.Yearly[0].PrincipalTry);
        AssertSame(2000m, schedule.Yearly[2].PrincipalTry);
        AssertSame(5960m, schedule.Yearly[0].PaymentTry);
        AssertSame(2140m, schedule.Yearly[2].PaymentTry);
        AssertSame(6000m, schedule.Yearly[0].EndingBalanceTry);
        AssertSame(2000m, schedule.Yearly[1].EndingBalanceTry);
        Assert.Equal(0m, schedule.Yearly[2].EndingBalanceTry);
    }

    // CB-3: 13 months: the second year is a single month.
    [Fact]
    public void A_Thirteen_Month_Plan_Ends_With_A_One_Month_Year()
    {
        var schedule = Ok(Input(term: 13));

        Assert.Equal([12, 1], schedule.Yearly.Select(y => y.Months));
        AssertSame(1438.10773895347620m, schedule.Yearly[0].InterestTry);
        AssertSame(17.27810836699921m, schedule.Yearly[1].InterestTry);
        AssertSame(9136.09458165003889m, schedule.Yearly[0].PrincipalTry);
        AssertSame(863.90541834996043m, schedule.Yearly[1].PrincipalTry);
        AssertSame(863.90541834996043m, schedule.Yearly[0].EndingBalanceTry);
        Assert.Equal(0m, schedule.Yearly[1].EndingBalanceTry);
    }

    // CB-3: interest only: 2 400 a year, the principal falls due in the last month, which is a year of its own (25 months).
    [Fact]
    public void An_Interest_Only_Plan_Repays_The_Principal_In_The_Last_Year()
    {
        var schedule = Ok(Input(term: 25, method: RepaymentMethod.Bullet));

        Assert.Equal([12, 12, 1], schedule.Yearly.Select(y => y.Months));
        Assert.Equal([2400m, 2400m, 200m], schedule.Yearly.Select(y => y.InterestTry));
        Assert.Equal([0m, 0m, 10_000m], schedule.Yearly.Select(y => y.PrincipalTry));
        Assert.Equal([2400m, 2400m, 10_200m], schedule.Yearly.Select(y => y.PaymentTry));
        Assert.Equal([10_000m, 10_000m, 0m], schedule.Yearly.Select(y => y.EndingBalanceTry));
    }

    // CB-3: the years add up to the plan's totals EXACTLY (decimal, no rounding), and the loan's principal; each year is also the sum of its rows.
    [Theory]
    [InlineData(12, RepaymentMethod.Annuity)]
    [InlineData(24, RepaymentMethod.Annuity)]
    [InlineData(37, RepaymentMethod.Annuity)]
    [InlineData(360, RepaymentMethod.Annuity)]
    [InlineData(30, RepaymentMethod.EqualPrincipal)]
    [InlineData(37, RepaymentMethod.EqualPrincipal)]
    [InlineData(360, RepaymentMethod.EqualPrincipal)]
    [InlineData(25, RepaymentMethod.Bullet)]
    [InlineData(37, RepaymentMethod.Bullet)]
    public void The_Years_Add_Up_To_The_Totals_Exactly_And_Each_Year_Is_The_Sum_Of_Its_Rows(int term, RepaymentMethod method)
    {
        var schedule = Ok(Input(principal: 12_345.67m, rate: 0.0137m, term: term, method: method));

        Assert.Equal(schedule.TotalInterestTry, schedule.Yearly.Sum(y => y.InterestTry));
        Assert.Equal(schedule.TotalPaymentTry, schedule.Yearly.Sum(y => y.PaymentTry));
        AssertSame(12_345.67m, schedule.Yearly.Sum(y => y.PrincipalTry));
        Assert.Equal((term + 11) / 12, schedule.Yearly.Count);
        Assert.Equal(term, schedule.Yearly.Sum(y => y.Months));

        for (var i = 0; i < schedule.Yearly.Count; i++)
        {
            var rows = schedule.Rows.Skip(12 * i).Take(12).ToList();
            var year = schedule.Yearly[i];
            Assert.Equal(i + 1, year.Year);
            Assert.Equal(rows.Count, year.Months);
            AssertSame(rows.Sum(r => r.InterestTry), year.InterestTry);
            AssertSame(rows.Sum(r => r.PrincipalTry), year.PrincipalTry);
            AssertSame(rows.Sum(r => r.InstallmentTry), year.PaymentTry);
            Assert.Equal(rows[^1].RemainingTry, year.EndingBalanceTry);
        }
    }

    // CB-3: with no interest every year is principal only; the totals agree.
    [Fact]
    public void A_Plan_Without_Interest_Has_Years_Of_Principal_Only()
    {
        var schedule = Ok(Input(principal: 1_200m, rate: 0m, term: 24));

        Assert.Equal([0m, 0m], schedule.Yearly.Select(y => y.InterestTry));
        Assert.Equal(schedule.TotalPaymentTry, schedule.Yearly.Sum(y => y.PaymentTry));
        AssertSame(600m, schedule.Yearly[0].PrincipalTry);
        Assert.Equal(0m, schedule.EffectiveAnnualRate);
    }

    // Same input, same output.
    [Fact]
    public void The_Summary_Is_Deterministic()
    {
        var first = Ok(Input(term: 37));
        var second = Ok(Input(term: 37));

        Assert.Equal(first.EffectiveAnnualRate, second.EffectiveAnnualRate);
        Assert.Equal(first.Yearly, second.Yearly);
    }
}
