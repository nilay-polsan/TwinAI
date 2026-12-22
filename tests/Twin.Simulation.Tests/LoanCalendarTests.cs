using Twin.Simulation;

namespace Twin.Simulation.Tests;

/// <summary>
/// Spec 0054. Every date below was worked out independently with Python's datetime (not with the engine): the k-th due date is the start date plus
/// k months counted from the start date itself (never chained), clamped to the last day of a shorter month.
/// </summary>
public class LoanCalendarTests
{
    private static DateOnly D(string text) => DateOnly.ParseExact(text, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    // 12 000 TRY, no interest: 1 000 a month, so every figure is round and worked out by hand.
    private static LoanInput ZeroRate(int term = 12, decimal principal = 12_000m) =>
        new(principal, 0m, RatePeriod.Monthly, term, RepaymentMethod.Annuity);

    private static LoanAging Ok(LoanInput input, string start, string asOf, decimal paid)
    {
        var result = LoanEngine.Aging(input, D(start), D(asOf), paid);
        Assert.True(result.IsSuccess, "Expected success but got: " + string.Join(", ", result.Errors.Select(e => $"{e.Field}:{e.Code}")));
        return result.Value!;
    }

    private static string[] Codes(LoanInput input, string start, string asOf, decimal paid) =>
        LoanEngine.Aging(input, D(start), D(asOf), paid).Errors.Select(e => $"{e.Field}:{e.Code}").OrderBy(x => x, StringComparer.Ordinal).ToArray();

    private static (decimal Amount, int Count) Of(LoanAging aging, AgingBand band)
    {
        var bucket = aging.Buckets.Single(b => b.Band == band);
        return (bucket.OverdueTry, bucket.InstallmentCount);
    }

    // CB-1: the due dates.
    [Theory]
    [InlineData("2026-01-15", 3, "2026-02-15,2026-03-15,2026-04-15")]
    [InlineData("2026-01-31", 4, "2026-02-28,2026-03-31,2026-04-30,2026-05-31")] // 31 Jan: February clamps, March is the 31st again (not chained)
    [InlineData("2024-01-31", 2, "2024-02-29,2024-03-31")] // a leap year
    [InlineData("2023-12-31", 3, "2024-01-31,2024-02-29,2024-03-31")] // across a year end into a leap February
    [InlineData("2026-11-30", 3, "2026-12-30,2027-01-30,2027-02-28")]
    [InlineData("2026-01-01", 1, "2026-02-01")]
    public void The_Due_Dates_Are_The_Start_Date_Plus_k_Months_Clamped_To_The_Month_End(string start, int term, string expected)
    {
        var result = LoanEngine.DueDates(D(start), term);

        Assert.True(result.IsSuccess);
        Assert.Equal(expected.Split(','), result.Value!.Select(d => d.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void A_Long_Term_Keeps_Counting_From_The_Start_Date()
    {
        var dates = LoanEngine.DueDates(D("2024-02-29"), 12).Value!;
        Assert.Equal(D("2025-02-28"), dates[^1]); // 12 months after 29 Feb 2024

        var longest = LoanEngine.DueDates(D("2100-12-31"), 360).Value!;
        Assert.Equal(360, longest.Count);
        Assert.Equal(D("2130-12-31"), longest[^1]);
    }

    [Theory]
    [InlineData("2000-01-01", true)]
    [InlineData("2100-12-31", true)]
    [InlineData("1999-12-31", false)]
    [InlineData("2101-01-01", false)]
    [InlineData("0001-01-01", false)]
    public void The_Start_Date_Must_Lie_Between_2000_And_2100(string start, bool valid)
    {
        var result = LoanEngine.DueDates(D(start), 12);

        Assert.Equal(valid, result.IsSuccess);
        if (!valid)
        {
            Assert.Equal(["startDate:outOfRange"], result.Errors.Select(e => $"{e.Field}:{e.Code}"));
        }
    }

    [Fact]
    public void A_Term_Outside_The_Plan_Range_Is_Left_To_The_Plan_To_Reject()
    {
        // The plan names the term error; the dates only refuse a start date outside the range, so no double report and no exception.
        Assert.True(LoanEngine.DueDates(D("2026-01-01"), 0).IsSuccess);
        Assert.Empty(LoanEngine.DueDates(D("2026-01-01"), 361).Value!);
    }

    // CB-2: the age of an instalment is the real number of days between its due date and today; the band edges are 0, 30/31, 60/61, 90/91.
    [Theory]
    [InlineData("2026-02-01", AgingBand.Current)] // 0 days: due today
    [InlineData("2026-02-02", AgingBand.Days1To30)] // 1
    [InlineData("2026-03-03", AgingBand.Days1To30)] // 30
    [InlineData("2026-03-04", AgingBand.Days31To60)] // 31
    [InlineData("2026-04-02", AgingBand.Days31To60)] // 60
    [InlineData("2026-04-03", AgingBand.Days61To90)] // 61
    [InlineData("2026-05-02", AgingBand.Days61To90)] // 90
    [InlineData("2026-05-03", AgingBand.Over90)] // 91
    public void The_Real_Days_Late_Pick_The_Band(string asOf, AgingBand expected)
    {
        // One 1 000 TRY instalment, due 2026-02-01 (start 2026-01-01).
        var aging = Ok(ZeroRate(term: 1, principal: 1_000m), "2026-01-01", asOf, paid: 0m);

        Assert.Equal((1_000m, 1), Of(aging, expected));
        foreach (var band in Enum.GetValues<AgingBand>().Where(b => b != expected))
        {
            Assert.Equal((0m, 0), Of(aging, band));
        }

        Assert.Equal(1_000m, aging.TotalOverdueTry);
        Assert.Equal(0m, aging.NotYetDueTry);
        Assert.Equal(0m, aging.RemainingPrincipalTry);
    }

    [Fact]
    public void An_Instalment_Not_Yet_Due_Is_Not_Late()
    {
        var aging = Ok(ZeroRate(term: 1, principal: 1_000m), "2026-01-01", "2026-01-31", paid: 0m);

        Assert.Equal(0m, aging.TotalOverdueTry);
        Assert.Equal(1_000m, aging.NotYetDueTry);
        Assert.Equal(1_000m, aging.RemainingPrincipalTry);
        Assert.All(aging.Buckets, b => Assert.Equal((0m, 0), (b.OverdueTry, b.InstallmentCount)));
    }

    // The calendar can disagree with the 30-day month: start 31 Jan, today 30 Apr. Due 28 Feb (61 days ago), 31 Mar (30) and 30 Apr (0).
    // With months it would be 60, 30 and 0, so the 28 Feb instalment moves from 31-60 to 61-90.
    [Fact]
    public void The_Calendar_Can_Age_An_Instalment_One_Band_Past_The_30_Day_Month()
    {
        var calendar = Ok(ZeroRate(), "2026-01-31", "2026-04-30", paid: 0m);
        var months = LoanEngine.Aging(ZeroRate(), asOfMonth: 3, paidTry: 0m).Value!;

        Assert.Equal((1_000m, 1), Of(calendar, AgingBand.Current));
        Assert.Equal((1_000m, 1), Of(calendar, AgingBand.Days1To30));
        Assert.Equal((0m, 0), Of(calendar, AgingBand.Days31To60));
        Assert.Equal((1_000m, 1), Of(calendar, AgingBand.Days61To90));
        Assert.Equal(3_000m, calendar.TotalOverdueTry);
        Assert.Equal(9_000m, calendar.NotYetDueTry);
        Assert.Equal(9_000m, calendar.RemainingPrincipalTry);

        Assert.Equal((1_000m, 1), Of(months, AgingBand.Days31To60));
        Assert.Equal((0m, 0), Of(months, AgingBand.Days61To90));
    }

    // CB-2: payments still cover the oldest instalment first.
    [Fact]
    public void Payments_Cover_The_Oldest_Instalment_First()
    {
        // Paid 1 500: 28 Feb is paid, 31 Mar has 500 left (30 days late), 30 Apr is whole (due today).
        var aging = Ok(ZeroRate(), "2026-01-31", "2026-04-30", paid: 1_500m);

        Assert.Equal((0m, 0), Of(aging, AgingBand.Days61To90));
        Assert.Equal((500m, 1), Of(aging, AgingBand.Days1To30));
        Assert.Equal((1_000m, 1), Of(aging, AgingBand.Current));
        Assert.Equal(1_500m, aging.TotalOverdueTry);
    }

    [Fact]
    public void The_Half_Cent_Tolerance_Holds_With_Dates()
    {
        // 1 000 over 3 months is 3 x 333.3333...: paying 1 000 leaves nothing (the ~1e-25 decimal residue is not an overdue instalment).
        var input = new LoanInput(1_000m, 0m, RatePeriod.Monthly, 3, RepaymentMethod.Annuity);
        var aging = Ok(input, "2026-01-01", "2026-04-15", paid: 1_000m);

        Assert.Equal(0m, aging.TotalOverdueTry);
        Assert.All(aging.Buckets, b => Assert.Equal(0, b.InstallmentCount));
    }

    [Fact]
    public void The_Remaining_Principal_Is_The_Balance_After_The_Last_Due_Instalment()
    {
        // Two instalments due by 2026-04-30 of a 12 000 TRY plan starting 2026-01-31 (28 Feb, 31 Mar): 10 000 left, whatever was paid.
        var aging = Ok(ZeroRate(), "2026-01-31", "2026-04-29", paid: 12_000m);

        Assert.Equal(10_000m, aging.RemainingPrincipalTry);
        Assert.Equal(0m, aging.TotalOverdueTry);
    }

    // CB-3: validation, every error at once, nothing silently corrected.
    [Fact]
    public void Today_Must_Not_Precede_The_Start_Date()
    {
        Assert.Equal(["asOfDate:outOfRange"], Codes(ZeroRate(), "2026-03-01", "2026-02-28", 0m));
    }

    [Fact]
    public void Today_Equal_To_The_Start_Date_Is_Allowed_And_Nothing_Is_Due_Yet()
    {
        var aging = Ok(ZeroRate(), "2026-03-01", "2026-03-01", paid: 0m);

        Assert.Equal(0m, aging.TotalOverdueTry);
        Assert.Equal(12_000m, aging.NotYetDueTry);
        Assert.Equal(12_000m, aging.RemainingPrincipalTry);
    }

    [Fact]
    public void Both_Dates_Are_Checked_Against_The_Range_At_Once()
    {
        Assert.Equal(["asOfDate:outOfRange", "startDate:outOfRange"], Codes(ZeroRate(), "1999-01-01", "2101-01-01", 0m));
        Assert.Equal(["asOfDate:outOfRange"], Codes(ZeroRate(), "2100-12-31", "2101-01-01", 0m));
    }

    [Fact]
    public void Plan_Date_And_Payment_Errors_Are_Reported_Together()
    {
        var bad = new LoanInput(0m, 2m, RatePeriod.Monthly, 0, RepaymentMethod.Annuity);

        Assert.Equal(
            ["asOfDate:outOfRange", "paidTry:outOfRange", "principal:outOfRange", "rate:outOfRange", "startDate:outOfRange", "term:outOfRange"],
            Codes(bad, "1999-01-01", "1998-01-01", -1m));
    }

    [Fact]
    public void A_Payment_Above_The_Plan_Is_Still_Refused()
    {
        Assert.Equal(["paidTry:outOfRange"], Codes(ZeroRate(), "2026-01-01", "2026-06-01", 12_000.01m));
        Assert.Equal(["paidTry:tooManyDecimals"], Codes(ZeroRate(), "2026-01-01", "2026-06-01", 1.0000001m));
    }

    [Fact]
    public void The_Same_Input_Gives_The_Same_Output()
    {
        var first = Ok(ZeroRate(), "2026-01-31", "2026-08-31", 3_000m);
        var second = Ok(ZeroRate(), "2026-01-31", "2026-08-31", 3_000m);

        Assert.Equal(first.Buckets, second.Buckets);
        Assert.Equal(first.TotalOverdueTry, second.TotalOverdueTry);
        Assert.Equal(first.RemainingPrincipalTry, second.RemainingPrincipalTry);
    }

    // The months overload is unchanged: the same plan and month give the same aging as before, with or without the new code in the engine.
    [Fact]
    public void The_Month_Overload_Still_Ages_By_Thirty_Day_Months()
    {
        var aging = LoanEngine.Aging(ZeroRate(), asOfMonth: 6, paidTry: 0m).Value!;

        Assert.Equal((2_000m, 2), Of(aging, AgingBand.Over90));
        Assert.Equal(6_000m, aging.TotalOverdueTry);
    }
}
