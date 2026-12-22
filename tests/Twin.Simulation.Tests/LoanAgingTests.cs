using Twin.Simulation;

namespace Twin.Simulation.Tests;

/// <summary>
/// Spec 0046. Reference values are worked out by hand on plans whose instalments are round (a zero-rate loan: 12 000 TRY over 12 months is
/// 1 000 a month; a bullet loan of 10 000 at 2 % over 3 months is 200, 200, 10 200), independently of the engine.
/// </summary>
public class LoanAgingTests
{
    private static LoanInput ZeroRate(int term = 12, decimal principal = 12_000m) =>
        new(principal, 0m, RatePeriod.Monthly, term, RepaymentMethod.Annuity);

    private static LoanAging Ok(LoanInput input, int asOfMonth, decimal paid)
    {
        var result = LoanEngine.Aging(input, asOfMonth, paid);
        Assert.True(result.IsSuccess, "Expected success but got: " + string.Join(", ", result.Errors.Select(e => $"{e.Field}:{e.Code}")));
        return result.Value!;
    }

    private static string[] Codes(LoanInput input, int asOfMonth, decimal paid) =>
        LoanEngine.Aging(input, asOfMonth, paid).Errors.Select(e => $"{e.Field}:{e.Code}").OrderBy(x => x, StringComparer.Ordinal).ToArray();

    private static (decimal Amount, int Count) Of(LoanAging aging, AgingBand band)
    {
        var bucket = aging.Buckets.Single(b => b.Band == band);
        return (bucket.OverdueTry, bucket.InstallmentCount);
    }

    // CB-2, CB-3: nothing paid, month 6 of 12. Age is (6 - month) x 30 days: month 6 is 0 (current), 5 is 30, 4 is 60, 3 is 90, 2 is 120 and 1 is 150 (over 90).
    [Fact]
    public void With_Nothing_Paid_Every_Due_Instalment_Sits_In_The_Band_Of_Its_Age()
    {
        var aging = Ok(ZeroRate(), asOfMonth: 6, paid: 0m);

        Assert.Equal([AgingBand.Current, AgingBand.Days1To30, AgingBand.Days31To60, AgingBand.Days61To90, AgingBand.Over90], aging.Buckets.Select(b => b.Band));
        Assert.Equal((1_000m, 1), Of(aging, AgingBand.Current));
        Assert.Equal((1_000m, 1), Of(aging, AgingBand.Days1To30));
        Assert.Equal((1_000m, 1), Of(aging, AgingBand.Days31To60));
        Assert.Equal((1_000m, 1), Of(aging, AgingBand.Days61To90));
        Assert.Equal((2_000m, 2), Of(aging, AgingBand.Over90));
        Assert.Equal(6_000m, aging.TotalOverdueTry);
        Assert.Equal(6_000m, aging.NotYetDueTry);
        Assert.Equal(6_000m, aging.RemainingPrincipalTry);
    }

    // The band edges: 30 days is still 1-30, 60 is 31-60, 90 is 61-90 and one month more (120) is over 90.
    [Theory]
    [InlineData(1, AgingBand.Days1To30)]
    [InlineData(2, AgingBand.Days31To60)]
    [InlineData(3, AgingBand.Days61To90)]
    [InlineData(4, AgingBand.Over90)]
    public void A_Single_Unpaid_Instalment_Falls_In_The_Band_Of_Its_Months_Late(int monthsLate, AgingBand expected)
    {
        // Month 12 is "today"; the payments cover the oldest instalments up to the one before the first unpaid. The oldest unpaid instalment
        // is then monthsLate months old and is the only one in its band (the newer unpaid ones sit in the younger bands).
        var asOf = 12;
        var firstUnpaidMonth = asOf - monthsLate;

        var aging = Ok(ZeroRate(), asOf, paid: (firstUnpaidMonth - 1) * 1_000m);

        Assert.Equal(1_000m, Of(aging, expected).Amount);
        Assert.Equal(1, Of(aging, expected).Count);
    }

    // CB-2: a partial payment is allocated to the oldest instalments first.
    [Fact]
    public void A_Payment_Covers_The_Oldest_Instalments_First_And_Can_Be_Partial()
    {
        var aging = Ok(ZeroRate(), asOfMonth: 6, paid: 2_500m);

        Assert.Equal((0m, 0), Of(aging, AgingBand.Over90));
        Assert.Equal((500m, 1), Of(aging, AgingBand.Days61To90));
        Assert.Equal((1_000m, 1), Of(aging, AgingBand.Days31To60));
        Assert.Equal((1_000m, 1), Of(aging, AgingBand.Days1To30));
        Assert.Equal((1_000m, 1), Of(aging, AgingBand.Current));
        Assert.Equal(3_500m, aging.TotalOverdueTry);
        Assert.Equal(6_000m, aging.NotYetDueTry);
    }

    [Fact]
    public void A_Half_Paid_Current_Instalment_Counts_As_One_With_The_Unpaid_Half()
    {
        var aging = Ok(ZeroRate(), asOfMonth: 6, paid: 5_500m);

        Assert.Equal((500m, 1), Of(aging, AgingBand.Current));
        Assert.Equal(500m, aging.TotalOverdueTry);
        Assert.Equal(6_000m, aging.NotYetDueTry);
    }

    // The ends of the range: month 0 (nothing is due yet) and the last month; nothing paid and everything paid.
    [Fact]
    public void At_Month_Zero_Nothing_Is_Due_And_The_Whole_Plan_Is_Not_Yet_Due()
    {
        var aging = Ok(ZeroRate(), asOfMonth: 0, paid: 0m);

        Assert.All(aging.Buckets, b => Assert.Equal((0m, 0), (b.OverdueTry, b.InstallmentCount)));
        Assert.Equal(0m, aging.TotalOverdueTry);
        Assert.Equal(12_000m, aging.NotYetDueTry);
        Assert.Equal(12_000m, aging.RemainingPrincipalTry);
    }

    [Fact]
    public void At_The_Last_Month_Fully_Paid_Nothing_Is_Overdue_And_Nothing_Remains()
    {
        var aging = Ok(ZeroRate(), asOfMonth: 12, paid: 12_000m);

        Assert.All(aging.Buckets, b => Assert.Equal((0m, 0), (b.OverdueTry, b.InstallmentCount)));
        Assert.Equal(0m, aging.TotalOverdueTry);
        Assert.Equal(0m, aging.NotYetDueTry);
        Assert.Equal(0m, aging.RemainingPrincipalTry);
    }

    [Fact]
    public void At_The_Last_Month_With_Nothing_Paid_The_Whole_Plan_Is_Due_And_Eight_Instalments_Are_Over_Ninety_Days()
    {
        var aging = Ok(ZeroRate(), asOfMonth: 12, paid: 0m);

        Assert.Equal((1_000m, 1), Of(aging, AgingBand.Current));
        Assert.Equal((1_000m, 1), Of(aging, AgingBand.Days1To30));
        Assert.Equal((1_000m, 1), Of(aging, AgingBand.Days31To60));
        Assert.Equal((1_000m, 1), Of(aging, AgingBand.Days61To90));
        Assert.Equal((8_000m, 8), Of(aging, AgingBand.Over90));
        Assert.Equal(12_000m, aging.TotalOverdueTry);
        Assert.Equal(0m, aging.NotYetDueTry);
    }

    // A bullet loan: 10 000 at 2 % a month over 3 months, instalments 200, 200 and 10 200. Paid 250: month 1 is covered, month 2 has 150 left (30 days late).
    [Fact]
    public void A_Bullet_Loan_Is_Aged_By_Its_Own_Instalments()
    {
        var input = new LoanInput(10_000m, 0.02m, RatePeriod.Monthly, 3, RepaymentMethod.Bullet);

        var aging = Ok(input, asOfMonth: 3, paid: 250m);

        Assert.Equal((150m, 1), Of(aging, AgingBand.Days1To30));
        Assert.Equal((10_200m, 1), Of(aging, AgingBand.Current));
        Assert.Equal(10_350m, aging.TotalOverdueTry);
        Assert.Equal(0m, aging.NotYetDueTry);
        Assert.Equal(0m, aging.RemainingPrincipalTry);
    }

    // The remaining principal follows the plan at the chosen month, not the payments: month 1 of the same bullet loan still owes the whole principal.
    [Fact]
    public void The_Remaining_Principal_Is_The_Plans_Balance_At_That_Month()
    {
        var bullet = new LoanInput(10_000m, 0.02m, RatePeriod.Monthly, 3, RepaymentMethod.Bullet);
        var equalPrincipal = new LoanInput(12_000m, 0.01m, RatePeriod.Monthly, 12, RepaymentMethod.EqualPrincipal);

        Assert.Equal(10_000m, Ok(bullet, 1, 0m).RemainingPrincipalTry);
        Assert.Equal(9_000m, Ok(equalPrincipal, 3, 0m).RemainingPrincipalTry);
    }

    // With interest the instalments are not round; every figure must still be the schedule's own instalment (the engine adds no rounding of its own).
    [Fact]
    public void With_Interest_The_Bands_Hold_The_Schedules_Own_Instalments()
    {
        var input = new LoanInput(10_000m, 0.02m, RatePeriod.Monthly, 12, RepaymentMethod.Annuity);
        var schedule = LoanEngine.Schedule(input).Value!;

        var aging = Ok(input, asOfMonth: 3, paid: 0m);

        Assert.Equal(schedule.Rows[2].InstallmentTry, Of(aging, AgingBand.Current).Amount);
        Assert.Equal(schedule.Rows[1].InstallmentTry, Of(aging, AgingBand.Days1To30).Amount);
        Assert.Equal(schedule.Rows[0].InstallmentTry, Of(aging, AgingBand.Days31To60).Amount);
        Assert.Equal(schedule.Rows[0].InstallmentTry + schedule.Rows[1].InstallmentTry + schedule.Rows[2].InstallmentTry, aging.TotalOverdueTry);
    }

    // CB-3 last sentence: the bands plus what is not yet due are what the plan still asks for after the payments. A decimal carries 28 digits, so the sums of unrounded
    // instalments agree to a billionth of a lira, far below the cent shown (the same judged tolerance as spec 0044).
    [Theory]
    [InlineData("12345.67", "0.0137", 37, RepaymentMethod.Annuity, 20, "3000.5")]
    [InlineData("12345.67", "0.0137", 37, RepaymentMethod.EqualPrincipal, 20, "0")]
    [InlineData("12345.67", "0.0137", 37, RepaymentMethod.Bullet, 37, "999.99")]
    [InlineData("999999999999.99", "0.0001", 360, RepaymentMethod.Annuity, 300, "500000000000")]
    public void The_Bands_Plus_Not_Yet_Due_Equal_The_Plan_Less_The_Payments(string principal, string rate, int term, RepaymentMethod method, int asOf, string paid)
    {
        var input = new LoanInput(decimal.Parse(principal, System.Globalization.CultureInfo.InvariantCulture), decimal.Parse(rate, System.Globalization.CultureInfo.InvariantCulture), RatePeriod.Monthly, term, method);
        var total = LoanEngine.Schedule(input).Value!.TotalPaymentTry;
        var paidTry = decimal.Parse(paid, System.Globalization.CultureInfo.InvariantCulture);

        var aging = Ok(input, asOf, paidTry);

        Assert.InRange(Math.Abs(aging.Buckets.Sum(b => b.OverdueTry) + aging.NotYetDueTry - (total - paidTry)), 0m, 0.000000001m);
        Assert.Equal(aging.Buckets.Sum(b => b.OverdueTry), aging.TotalOverdueTry);
    }

    // Paying the whole plan with a figure a person can type (at most six decimals) is accepted and leaves nothing overdue, though a decimal plan total can sit
    // 1e-24 away from it (12 345.67 / 37 repeats): that residue is neither "more than the plan asks" nor an overdue instalment. The tolerance is half a cent
    // (spec 0047, which widened spec 0046's billionth), so that residue is far inside it.
    [Theory]
    [InlineData(RepaymentMethod.Annuity, "0")]
    [InlineData(RepaymentMethod.EqualPrincipal, "0")]
    [InlineData(RepaymentMethod.Bullet, "0.0137")]
    public void Paying_The_Whole_Plan_Leaves_Nothing_Overdue_And_No_Instalment_Counted(RepaymentMethod method, string rate)
    {
        var input = new LoanInput(12_345.67m, decimal.Parse(rate, System.Globalization.CultureInfo.InvariantCulture), RatePeriod.Monthly, 37, method);
        var total = decimal.Round(LoanEngine.Schedule(input).Value!.TotalPaymentTry, 6);

        var aging = Ok(input, asOfMonth: 37, paid: total);

        Assert.All(aging.Buckets, b => Assert.Equal((0m, 0), (b.OverdueTry, b.InstallmentCount)));
        Assert.Equal(0m, aging.TotalOverdueTry);
    }

    // Found by scanning 24 000 zero-rate plans (spec 0046 build): the plan total of 1 009.99 over 15 months is 1 009.99 less or more than 1e-24, so paying exactly
    // 1 009.99 was refused as "more than the plan asks"; for 1 000.37 over 15 months it left a 1e-24 "unpaid" instalment counted as overdue.
    [Theory]
    [InlineData("1009.99")]
    [InlineData("1000.37")]
    public void Paying_The_Typed_Principal_Of_A_Zero_Rate_Plan_Is_Accepted_And_Leaves_Nothing_Overdue(string principal)
    {
        var amount = decimal.Parse(principal, System.Globalization.CultureInfo.InvariantCulture);

        var aging = Ok(ZeroRate(term: 15, principal: amount), asOfMonth: 15, paid: amount);

        Assert.All(aging.Buckets, b => Assert.Equal((0m, 0), (b.OverdueTry, b.InstallmentCount)));
    }

    // Spec 0047: the tolerance is half a cent (the screen shows two decimals). A shortfall below it is paid, from it upwards it is overdue: both sides of the edge.
    // (Spec 0046 judged a millionth as overdue; that test moved to this edge, which it judges just as strictly.)
    [Theory]
    [InlineData("11999.995", "0.005", 1)]
    [InlineData("11999.99", "0.01", 1)]
    [InlineData("11999.994999", "0.005001", 1)]
    [InlineData("11999.995001", "0", 0)]
    [InlineData("11999.999999", "0", 0)]
    public void A_Shortfall_Below_Half_A_Cent_Is_Paid_And_From_Half_A_Cent_It_Is_Overdue(string paid, string overdue, int count)
    {
        var aging = Ok(ZeroRate(), asOfMonth: 12, paid: decimal.Parse(paid, System.Globalization.CultureInfo.InvariantCulture));

        Assert.Equal((decimal.Parse(overdue, System.Globalization.CultureInfo.InvariantCulture), count), Of(aging, AgingBand.Current));
        Assert.Equal(decimal.Parse(overdue, System.Globalization.CultureInfo.InvariantCulture), aging.TotalOverdueTry);
    }

    // CB-1: the figure the screen shows (11 347,15) is accepted whether the real plan total is a little below (rounded up on screen) or above it (rounded down).
    [Theory]
    [InlineData("11347.1515")]
    [InlineData("14347.1499")]
    public void The_Total_As_Shown_To_The_Cent_Pays_The_Whole_Plan(string principal)
    {
        var amount = decimal.Parse(principal, System.Globalization.CultureInfo.InvariantCulture);
        var shown = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);

        var aging = Ok(ZeroRate(principal: amount), asOfMonth: 12, paid: shown);

        Assert.All(aging.Buckets, b => Assert.Equal((0m, 0), (b.OverdueTry, b.InstallmentCount)));
        Assert.Equal(0m, aging.TotalOverdueTry);
        Assert.Equal(0m, aging.NotYetDueTry);
    }

    // CB-1: the excess over the plan, half a cent at the most, is ignored (the plan is fully paid, nothing more).
    [Fact]
    public void An_Excess_Of_Up_To_Half_A_Cent_Is_Accepted_And_Ignored()
    {
        var aging = Ok(ZeroRate(), asOfMonth: 12, paid: 12_000.005m);

        Assert.All(aging.Buckets, b => Assert.Equal((0m, 0), (b.OverdueTry, b.InstallmentCount)));
        Assert.Equal(0m, aging.NotYetDueTry);
    }

    // CB-2 at an instalment edge in the middle of the plan: the payments reach 3 000 less 0.004, so month 3 counts as paid and the first unpaid one is month 4.
    [Fact]
    public void A_Shortfall_Below_Half_A_Cent_At_An_Instalment_Edge_Counts_That_Instalment_As_Paid()
    {
        var aging = Ok(ZeroRate(), asOfMonth: 6, paid: 2_999.996m);

        Assert.Equal((1_000m, 1), Of(aging, AgingBand.Current));
        Assert.Equal((1_000m, 1), Of(aging, AgingBand.Days1To30));
        Assert.Equal((1_000m, 1), Of(aging, AgingBand.Days31To60));
        Assert.Equal((0m, 0), Of(aging, AgingBand.Days61To90));
        Assert.Equal(3_000m, aging.TotalOverdueTry);
        Assert.Equal(6_000m, aging.NotYetDueTry);
    }

    // CB-4: what the tolerance forgives is the plan's shortfall, half a cent in all, not half a cent per instalment: 1 TRY over 360 months has instalments of
    // 0.0028 (each below half a cent), yet nothing paid must leave all but the first half cent of it overdue.
    [Fact]
    public void The_Tolerance_Forgives_Half_A_Cent_In_All_Not_Per_Instalment()
    {
        var input = ZeroRate(term: 360, principal: 1m);

        var aging = Ok(input, asOfMonth: 360, paid: 0m);

        var open = aging.Buckets.Sum(b => b.OverdueTry) + aging.NotYetDueTry;
        Assert.InRange(1m - open, 0m, 0.005m);
        Assert.True(aging.Buckets.Sum(b => b.InstallmentCount) >= 358, "nearly every instalment is still counted overdue");
    }

    // CB-4: bands + not yet due differ from (plan total - paid) by half a cent at most, for the three methods.
    [Theory]
    [InlineData(RepaymentMethod.Annuity, "2999.996")]
    [InlineData(RepaymentMethod.EqualPrincipal, "1000.003")]
    [InlineData(RepaymentMethod.Bullet, "0.001")]
    public void The_Sums_Agree_With_The_Plan_Less_The_Payments_To_Half_A_Cent(RepaymentMethod method, string paid)
    {
        var input = new LoanInput(12_000m, 0.02m, RatePeriod.Monthly, 12, method);
        var total = LoanEngine.Schedule(input).Value!.TotalPaymentTry;
        var paidTry = decimal.Parse(paid, System.Globalization.CultureInfo.InvariantCulture);

        var aging = Ok(input, 7, paidTry);

        Assert.InRange(Math.Abs(aging.Buckets.Sum(b => b.OverdueTry) + aging.NotYetDueTry - (total - paidTry)), 0m, 0.005m);
    }

    // At month 0 the remaining principal is the principal exactly (not rebuilt from the first row, which a decimal residue would blur).
    [Theory]
    [InlineData(RepaymentMethod.Annuity)]
    [InlineData(RepaymentMethod.EqualPrincipal)]
    public void At_Month_Zero_The_Remaining_Principal_Is_The_Principal_Exactly(RepaymentMethod method)
    {
        var aging = Ok(new LoanInput(12_345.67m, 0.0137m, RatePeriod.Monthly, 37, method), asOfMonth: 0, paid: 0m);

        Assert.Equal(12_345.67m, aging.RemainingPrincipalTry);
    }

    [Fact]
    public void The_Same_Input_Gives_The_Same_Aging()
    {
        var input = new LoanInput(12_345.67m, 0.0137m, RatePeriod.Monthly, 37, RepaymentMethod.Annuity);

        Assert.Equal(Ok(input, 20, 3_000.5m).TotalOverdueTry, Ok(input, 20, 3_000.5m).TotalOverdueTry);
        Assert.Equal(Ok(input, 20, 3_000.5m).NotYetDueTry, Ok(input, 20, 3_000.5m).NotYetDueTry);
    }

    // CB-4: validation, all errors at once, nothing silently corrected.
    [Theory]
    [InlineData(-1)]
    [InlineData(13)]
    public void The_Month_Must_Be_Between_Zero_And_The_Term(int asOf) =>
        Assert.Equal(["asOfMonth:outOfRange"], Codes(ZeroRate(), asOf, 0m));

    [Fact]
    public void The_Bounds_Of_The_Month_And_Of_The_Payment_Are_Valid()
    {
        Assert.Empty(Codes(ZeroRate(), 0, 0m));
        Assert.Empty(Codes(ZeroRate(), 12, 12_000m));
    }

    [Fact]
    public void The_Payment_Must_Not_Be_Negative_Nor_Above_What_The_Plan_Asks()
    {
        Assert.Equal(["paidTry:outOfRange"], Codes(ZeroRate(), 6, -0.01m));
        Assert.Equal(["paidTry:outOfRange"], Codes(ZeroRate(), 6, 12_000.01m));
        // Spec 0047: half a cent over the plan is accepted (the screen rounds to the cent); one millionth more than that is not.
        // (Spec 0046 refused 12 000.000001 here; that edge moved to 12 000.005, both sides tested.)
        Assert.Empty(Codes(ZeroRate(), 6, 12_000.005m));
        Assert.Equal(["paidTry:outOfRange"], Codes(ZeroRate(), 6, 12_000.005001m));
    }

    [Fact]
    public void The_Payment_Has_At_Most_Six_Decimals()
    {
        Assert.Empty(Codes(ZeroRate(), 6, 1.123456m));
        Assert.Equal(["paidTry:tooManyDecimals"], Codes(ZeroRate(), 6, 1.1234567m));
    }

    [Fact]
    public void Every_Wrong_Field_Is_Reported_At_Once()
    {
        var bad = new LoanInput(0m, 0.02m, RatePeriod.Monthly, 12, RepaymentMethod.Annuity);

        Assert.Equal(["asOfMonth:outOfRange", "paidTry:outOfRange", "principal:outOfRange"], Codes(bad, -1, -1m));
    }

    // When the term itself is wrong the month cannot be judged against it, and a payment cannot be judged against a plan that does not exist.
    [Fact]
    public void A_Wrong_Plan_Is_Reported_Without_Judging_The_Month_Or_The_Payment_Against_It()
    {
        var bad = new LoanInput(12_000m, 0m, RatePeriod.Monthly, 0, RepaymentMethod.Annuity);

        Assert.Equal(["term:outOfRange"], Codes(bad, 5, 1_000_000m));
    }

    [Fact]
    public void A_Result_That_Does_Not_Fit_A_Decimal_Is_Refused_Not_Thrown()
    {
        var huge = new LoanInput(1_000_000_000_000m, 1m, RatePeriod.Monthly, 360, RepaymentMethod.Annuity);

        Assert.Equal(["result:resultTooLarge"], Codes(huge, 10, 0m));
    }
}
