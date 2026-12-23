using Twin.Simulation;

namespace Twin.Simulation.Tests;

/// <summary>
/// Spec 0054 meets spec 0052 (BR-14 with BR-16): with real calendar days the late interest is still unpaid part x monthly late rate x (days late / 30), so the
/// days are the real day count instead of months x 30. Reference values were worked out by hand and checked with Python datetime and Decimal.
/// </summary>
public class LoanCalendarLateInterestTests
{
    private static readonly LateInterestRate ThreePercentMonthly = new(0.03m, RatePeriod.Monthly);

    // 12 000 TRY, no interest, 12 months: 1 000 a month.
    private static readonly LoanInput Plan = new(12_000m, 0m, RatePeriod.Monthly, 12, RepaymentMethod.Annuity);

    private static decimal Interest(LoanAging aging, AgingBand band) => aging.Buckets.Single(b => b.Band == band).LateInterestTry!.Value;

    // Start 31 Jan 2026: due 28 Feb, 31 Mar, 30 Apr, 31 May... On 30 Apr 2026 nothing is paid: 28 Feb is 61 days late, 31 Mar 30 days, 30 Apr 0 days.
    // Interest: 1000 x 0.03 x 61/30 = 61 in the 61-90 band, 1000 x 0.03 x 30/30 = 30 in the 1-30 band, none in the current band.
    [Fact]
    public void Dated_Late_Interest_Uses_The_Real_Days_Over_Thirty()
    {
        var result = LoanEngine.Aging(Plan, new DateOnly(2026, 1, 31), new DateOnly(2026, 4, 30), 0m, ThreePercentMonthly);

        Assert.True(result.IsSuccess);
        var aging = result.Value!;
        Assert.InRange(Interest(aging, AgingBand.Days61To90), 61m - 1e-9m, 61m + 1e-9m);
        Assert.InRange(Interest(aging, AgingBand.Days1To30), 30m - 1e-9m, 30m + 1e-9m);
        Assert.Equal(0m, Interest(aging, AgingBand.Current));
        Assert.InRange(aging.TotalLateInterestTry!.Value, 91m - 1e-9m, 91m + 1e-9m);
        Assert.Equal(3_000m, aging.TotalOverdueTry);
    }

    // The same plan counted in months (month 3 ends on 30 Apr) has no calendar: 60 and 30 days, so 60 + 30 = 90. The dated figure (91) is the real one.
    [Fact]
    public void The_Month_Count_Keeps_Thirty_Days_A_Month_And_Differs_From_The_Calendar()
    {
        var result = LoanEngine.Aging(Plan, 3, 0m, ThreePercentMonthly);

        Assert.True(result.IsSuccess);
        Assert.InRange(result.Value!.TotalLateInterestTry!.Value, 90m - 1e-9m, 90m + 1e-9m);
    }

    // The half cent forgiven (spec 0047) carries no interest with dates either: a payment of 3 000 less a quarter of a cent leaves nothing overdue to charge.
    [Fact]
    public void A_Forgiven_Half_Cent_Carries_No_Interest_With_Dates()
    {
        var result = LoanEngine.Aging(Plan, new DateOnly(2026, 1, 31), new DateOnly(2026, 4, 30), 2_999.9975m, ThreePercentMonthly);

        Assert.True(result.IsSuccess);
        Assert.Equal(0m, result.Value!.TotalLateInterestTry);
        Assert.Equal(0m, result.Value.TotalOverdueTry);
    }
}
