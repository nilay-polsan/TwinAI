using System.Globalization;
using Twin.Simulation;

namespace Twin.Simulation.Tests;

/// <summary>
/// Spec 0058 (BR-17): simple interest. The interest each month is the first principal times the monthly rate, whatever the balance. Reference values were worked out
/// independently of the engine (Python Decimal, 60 digits, a plain loop), compared to 1e-18.
/// </summary>
public class LoanSimpleInterestTests
{
    private const decimal Tolerance = 0.000000000000000001m;

    // principal, rate, period, term, method, total interest, total payment, first row (instalment, interest, principal, remaining), mid month, mid row, last row.
    public static IEnumerable<object[]> Cases() =>
    [
        ["12000", "0.02", RatePeriod.Monthly, 12, RepaymentMethod.Annuity, "2880", "14880", new[] { "1240", "240", "1000", "11000" }, 7, new[] { "1240", "240", "1000", "5000" }, new[] { "1240", "240", "1000", "0" }],
        ["12000", "0.02", RatePeriod.Monthly, 12, RepaymentMethod.EqualPrincipal, "2880", "14880", new[] { "1240", "240", "1000", "11000" }, 7, new[] { "1240", "240", "1000", "5000" }, new[] { "1240", "240", "1000", "0" }],
        ["12000", "0.02", RatePeriod.Monthly, 12, RepaymentMethod.Bullet, "2880", "14880", new[] { "240", "240", "0", "12000" }, 7, new[] { "240", "240", "0", "12000" }, new[] { "12240", "240", "12000", "0" }],
        ["100000", "0.24", RatePeriod.Annual, 24, RepaymentMethod.Annuity, "48000", "148000", new[] { "6166.666666666666666666666667", "2000", "4166.666666666666666666666667", "95833.333333333333333333333333" }, 13, new[] { "6166.666666666666666666666667", "2000", "4166.666666666666666666666667", "45833.333333333333333333333333" }, new[] { "6166.666666666666666666666667", "2000", "4166.666666666666666666666667", "0" }],
        ["100000", "0.24", RatePeriod.Annual, 24, RepaymentMethod.EqualPrincipal, "48000", "148000", new[] { "6166.666666666666666666666667", "2000", "4166.666666666666666666666667", "95833.333333333333333333333333" }, 13, new[] { "6166.666666666666666666666667", "2000", "4166.666666666666666666666667", "45833.333333333333333333333333" }, new[] { "6166.666666666666666666666667", "2000", "4166.666666666666666666666667", "0" }],
        ["100000", "0.24", RatePeriod.Annual, 24, RepaymentMethod.Bullet, "48000", "148000", new[] { "2000", "2000", "0", "100000" }, 13, new[] { "2000", "2000", "0", "100000" }, new[] { "102000", "2000", "100000", "0" }],
        ["1000", "0", RatePeriod.Monthly, 10, RepaymentMethod.Annuity, "0", "1000", new[] { "100", "0", "100", "900" }, 6, new[] { "100", "0", "100", "400" }, new[] { "100", "0", "100", "0" }],
        ["1000", "0.05", RatePeriod.Monthly, 1, RepaymentMethod.Annuity, "50", "1050", new[] { "1050", "50", "1000", "0" }, 1, new[] { "1050", "50", "1000", "0" }, new[] { "1050", "50", "1000", "0" }],
        ["1000", "0.05", RatePeriod.Monthly, 1, RepaymentMethod.Bullet, "50", "1050", new[] { "1050", "50", "1000", "0" }, 1, new[] { "1050", "50", "1000", "0" }, new[] { "1050", "50", "1000", "0" }],
        ["250000.5", "0.015", RatePeriod.Monthly, 360, RepaymentMethod.Annuity, "1350002.7", "1600003.2", new[] { "4444.453333333333333333333333", "3750.0075", "694.445833333333333333333333", "249306.054166666666666666666667" }, 181, new[] { "4444.453333333333333333333333", "3750.0075", "694.445833333333333333333333", "124305.804166666666666666666667" }, new[] { "4444.453333333333333333333333", "3750.0075", "694.445833333333333333333333", "0" }],
        ["1", "0.000001", RatePeriod.Monthly, 3, RepaymentMethod.EqualPrincipal, "0.000003", "1.000003", new[] { "0.333334333333333333333333", "0.000001", "0.333333333333333333333333", "0.666666666666666666666667" }, 2, new[] { "0.333334333333333333333333", "0.000001", "0.333333333333333333333333", "0.333333333333333333333333" }, new[] { "0.333334333333333333333333", "0.000001", "0.333333333333333333333333", "0" }],
        ["5000000", "0.45", RatePeriod.Annual, 60, RepaymentMethod.Annuity, "11250000", "16250000", new[] { "270833.333333333333333333333333", "187500", "83333.333333333333333333333333", "4916666.666666666666666666666667" }, 31, new[] { "270833.333333333333333333333333", "187500", "83333.333333333333333333333333", "2416666.666666666666666666666667" }, new[] { "270833.333333333333333333333333", "187500", "83333.333333333333333333333333", "0" }],
        ["1000", "1", RatePeriod.Monthly, 12, RepaymentMethod.Annuity, "12000", "13000", new[] { "1083.333333333333333333333333", "1000", "83.333333333333333333333333", "916.666666666666666666666667" }, 7, new[] { "1083.333333333333333333333333", "1000", "83.333333333333333333333333", "416.666666666666666666666667" }, new[] { "1083.333333333333333333333333", "1000", "83.333333333333333333333333", "0" }],
        ["33.33", "0.03", RatePeriod.Monthly, 7, RepaymentMethod.EqualPrincipal, "6.9993", "40.3293", new[] { "5.761328571428571428571429", "0.9999", "4.761428571428571428571429", "28.568571428571428571428571" }, 4, new[] { "5.761328571428571428571429", "0.9999", "4.761428571428571428571429", "14.284285714285714285714286" }, new[] { "5.761328571428571428571429", "0.9999", "4.761428571428571428571429", "0" }],
        ["9999999.999999", "0.0001", RatePeriod.Monthly, 5, RepaymentMethod.Bullet, "4999.9999999995", "10004999.9999989995", new[] { "999.9999999999", "999.9999999999", "0", "9999999.999999" }, 3, new[] { "999.9999999999", "999.9999999999", "0", "9999999.999999" }, new[] { "10000999.9999989999", "999.9999999999", "9999999.999999", "0" }],
    ];

    private static decimal Dec(string text) => decimal.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);

    private static void AssertRow(LoanRow row, string[] expected)
    {
        Assert.InRange(row.InstallmentTry, Dec(expected[0]) - Tolerance, Dec(expected[0]) + Tolerance);
        Assert.InRange(row.InterestTry, Dec(expected[1]) - Tolerance, Dec(expected[1]) + Tolerance);
        Assert.InRange(row.PrincipalTry, Dec(expected[2]) - Tolerance, Dec(expected[2]) + Tolerance);
        Assert.InRange(row.RemainingTry, Dec(expected[3]) - Tolerance, Dec(expected[3]) + Tolerance);
    }

    private static LoanSchedule Ok(LoanInput input)
    {
        var result = LoanEngine.Schedule(input);
        Assert.True(result.IsSuccess, "Expected success but got: " + string.Join(", ", result.Errors.Select(e => $"{e.Field}:{e.Code}")));
        return result.Value!;
    }

    // CB-1/CB-2: the simple plan of every method matches the independent values (totals, first, middle and last month).
    [Theory]
    [MemberData(nameof(Cases))]
    public void Simple_Plan_Matches_The_Independent_Values(string principal, string rate, RatePeriod period, int term, RepaymentMethod method, string totalInterest, string totalPayment, string[] first, int midMonth, string[] mid, string[] last)
    {
        var schedule = Ok(new LoanInput(Dec(principal), Dec(rate), period, term, method, InterestKind.Simple));

        Assert.Equal(term, schedule.Rows.Count);
        Assert.InRange(schedule.TotalInterestTry, Dec(totalInterest) - Tolerance, Dec(totalInterest) + Tolerance);
        Assert.InRange(schedule.TotalPaymentTry, Dec(totalPayment) - Tolerance, Dec(totalPayment) + Tolerance);
        AssertRow(schedule.Rows[0], first);
        AssertRow(schedule.Rows[midMonth - 1], mid);
        AssertRow(schedule.Rows[^1], last);
        Assert.Equal(0m, schedule.Rows[^1].RemainingTry);
    }

    // CB-2: the interest of every month is the same (first principal times the monthly rate), not a share of the falling balance.
    [Fact]
    public void Simple_Interest_Is_The_Same_Every_Month()
    {
        var schedule = Ok(new LoanInput(12_000m, 0.02m, RatePeriod.Monthly, 12, RepaymentMethod.EqualPrincipal, InterestKind.Simple));

        Assert.All(schedule.Rows, r => Assert.Equal(240m, r.InterestTry));
    }

    // CB-2: annuity and equal principal are the same flat plan with simple interest; the bullet plan is what it is with compound interest (it already charges the first principal).
    [Fact]
    public void Simple_Annuity_Equals_Equal_Principal_And_Simple_Bullet_Equals_Compound_Bullet()
    {
        var annuity = Ok(new LoanInput(100_000m, 0.24m, RatePeriod.Annual, 24, RepaymentMethod.Annuity, InterestKind.Simple));
        var equal = Ok(new LoanInput(100_000m, 0.24m, RatePeriod.Annual, 24, RepaymentMethod.EqualPrincipal, InterestKind.Simple));
        Assert.Equal(annuity.Rows, equal.Rows);

        var simpleBullet = Ok(new LoanInput(100_000m, 0.24m, RatePeriod.Annual, 24, RepaymentMethod.Bullet, InterestKind.Simple));
        var compoundBullet = Ok(new LoanInput(100_000m, 0.24m, RatePeriod.Annual, 24, RepaymentMethod.Bullet));
        Assert.Equal(compoundBullet.Rows, simpleBullet.Rows);
        Assert.Equal(compoundBullet.TotalInterestTry, simpleBullet.TotalInterestTry);
    }

    // CB-1/PB-1: a loan input without a kind is compound, and saying so explicitly gives the very same plan.
    [Theory]
    [InlineData(RepaymentMethod.Annuity)]
    [InlineData(RepaymentMethod.EqualPrincipal)]
    [InlineData(RepaymentMethod.Bullet)]
    public void Default_Kind_Is_Compound_And_Unchanged(RepaymentMethod method)
    {
        var implicitKind = new LoanInput(250_000.5m, 0.015m, RatePeriod.Monthly, 36, method);
        var explicitKind = new LoanInput(250_000.5m, 0.015m, RatePeriod.Monthly, 36, method, InterestKind.Compound);

        Assert.Equal(InterestKind.Compound, implicitKind.Kind);
        Assert.Equal(Ok(implicitKind).Rows, Ok(explicitKind).Rows);
        Assert.Equal(Ok(implicitKind).TotalInterestTry, Ok(explicitKind).TotalInterestTry);
    }

    // CB-1/PB-1: compound reference values of the existing plan stay (12 000 at 2 % over 12 months, annuity: 1 134.71515947... worked out independently in Python Decimal).
    [Fact]
    public void Compound_Annuity_Reference_Is_Unchanged()
    {
        var schedule = Ok(new LoanInput(12_000m, 0.02m, RatePeriod.Monthly, 12, RepaymentMethod.Annuity, InterestKind.Compound));

        Assert.InRange(schedule.Rows[0].InstallmentTry, 1_134.71515947m, 1_134.71515948m);
        Assert.Equal(240m, schedule.Rows[0].InterestTry);
    }

    // An unknown kind is refused on its own field.
    [Fact]
    public void An_Unknown_Kind_Is_Out_Of_Range()
    {
        var result = LoanEngine.Schedule(new LoanInput(12_000m, 0.02m, RatePeriod.Monthly, 12, RepaymentMethod.Annuity, (InterestKind)7));

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, e => e is { Field: "interestKind", Code: ValidationCodes.OutOfRange });
    }

    // CB-6: a prepayment on a simple-interest loan is refused, never computed with the wrong rule.
    [Fact]
    public void Prepayment_Is_Not_Supported_With_Simple_Interest()
    {
        var result = LoanEngine.Prepay(new LoanInput(12_000m, 0.02m, RatePeriod.Monthly, 12, RepaymentMethod.Annuity, InterestKind.Simple), 3, 1_000m, PrepaymentEffect.LowerInstallment);

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, e => e is { Field: "interestKind", Code: ValidationCodes.UnsupportedInterestKind });
    }

    // CB-5: the aging reads the simple plan: 12 000, 2 %, 12 months, simple, nothing paid, month 3: three instalments of 1 240 aged 60, 30 and 0 days.
    [Fact]
    public void Aging_Uses_The_Simple_Plan()
    {
        var result = LoanEngine.Aging(new LoanInput(12_000m, 0.02m, RatePeriod.Monthly, 12, RepaymentMethod.Annuity, InterestKind.Simple), 3, 0m);

        Assert.True(result.IsSuccess);
        var aging = result.Value!;
        Assert.Equal(1_240m, aging.Buckets.Single(b => b.Band == AgingBand.Days31To60).OverdueTry);
        Assert.Equal(1_240m, aging.Buckets.Single(b => b.Band == AgingBand.Days1To30).OverdueTry);
        Assert.Equal(1_240m, aging.Buckets.Single(b => b.Band == AgingBand.Current).OverdueTry);
        Assert.Equal(3_720m, aging.TotalOverdueTry);
    }
}
