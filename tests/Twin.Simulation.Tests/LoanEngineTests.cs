using Twin.Simulation;

namespace Twin.Simulation.Tests;

/// <summary>Spec 0044. Reference values were worked out independently of the engine (spec 0044 review: a separate F# computation).</summary>
public class LoanEngineTests
{
    private static LoanInput Input(decimal principal = 10_000m, decimal rate = 0.02m, RatePeriod period = RatePeriod.Monthly, int term = 12, RepaymentMethod method = RepaymentMethod.Annuity) =>
        new(principal, rate, period, term, method);

    private static LoanSchedule Ok(LoanInput input)
    {
        var result = LoanEngine.Schedule(input);
        Assert.True(result.IsSuccess, "Expected success but got: " + string.Join(", ", result.Errors.Select(e => $"{e.Field}:{e.Code}")));
        return result.Value!;
    }

    private static string[] Codes(LoanInput input) =>
        LoanEngine.Schedule(input).Errors.Select(e => $"{e.Field}:{e.Code}").OrderBy(x => x, StringComparer.Ordinal).ToArray();

    // CB-1, CB-3: annuity. 10 000 TRY, 2 % a month, 12 months: the instalment is 10 000 x 0.02 x 1.02^12 / (1.02^12 - 1) = 945.5960 (945.60 shown).
    [Fact]
    public void Annuity_Has_The_Same_Instalment_Every_Month_And_The_Hand_Computed_Value()
    {
        var schedule = Ok(Input());

        Assert.Equal(12, schedule.Rows.Count);
        Assert.Equal(945.60m, decimal.Round(schedule.Rows[0].InstallmentTry, 2, MidpointRounding.ToEven));
        Assert.Equal(200m, schedule.Rows[0].InterestTry);
        Assert.Equal(schedule.Rows[0].InstallmentTry - 200m, schedule.Rows[0].PrincipalTry);
        Assert.All(schedule.Rows.Take(11), r => Assert.Equal(schedule.Rows[0].InstallmentTry, r.InstallmentTry));
        // The last month repays what is left, which is the same instalment up to the residue of the 28-digit decimal.
        Assert.InRange(Math.Abs(schedule.Rows[11].InstallmentTry - schedule.Rows[0].InstallmentTry), 0m, 0.000000001m);
        Assert.Equal(Enumerable.Range(1, 12), schedule.Rows.Select(r => r.Month));
        Assert.Equal(0.02m, schedule.MonthlyRate);
    }

    /// <summary>A decimal carries 28 digits, so a repeating share (P / n) leaves a residue of about 1e-24; sums are judged to a billionth of a lira, far below the cent shown.</summary>
    private static void AssertSame(decimal expected, decimal actual) => Assert.InRange(Math.Abs(expected - actual), 0m, 0.000000001m);

    // CB-3: the loan ends at exactly zero (exact: the last month repays what is left), the principal shares add up to the principal, and the totals agree.
    [Theory]
    [InlineData(RepaymentMethod.Annuity)]
    [InlineData(RepaymentMethod.EqualPrincipal)]
    [InlineData(RepaymentMethod.Bullet)]
    public void Every_Method_Ends_At_Exactly_Zero_And_The_Parts_Add_Up(RepaymentMethod method)
    {
        var schedule = Ok(Input(principal: 12_345.67m, rate: 0.0137m, term: 37, method: method));

        Assert.Equal(0m, schedule.Rows[^1].RemainingTry);
        AssertSame(12_345.67m, schedule.Rows.Sum(r => r.PrincipalTry));
        Assert.Equal(schedule.Rows.Sum(r => r.InterestTry), schedule.TotalInterestTry);
        AssertSame(12_345.67m + schedule.TotalInterestTry, schedule.TotalPaymentTry);
        Assert.Equal(schedule.Rows.Sum(r => r.InstallmentTry), schedule.TotalPaymentTry);
        Assert.All(schedule.Rows, r => Assert.Equal(r.InterestTry + r.PrincipalTry, r.InstallmentTry));
    }

    // CB-3: equal principal. 12 000 TRY, 1 % a month, 12 months: 1 000 principal a month, interest 120 falling by 10, total interest 780.
    [Fact]
    public void EqualPrincipal_Has_A_Constant_Principal_Share_And_A_Falling_Instalment()
    {
        var schedule = Ok(Input(principal: 12_000m, rate: 0.01m, method: RepaymentMethod.EqualPrincipal));

        Assert.All(schedule.Rows, r => Assert.Equal(1_000m, r.PrincipalTry));
        Assert.Equal(1_120m, schedule.Rows[0].InstallmentTry);
        Assert.Equal(1_010m, schedule.Rows[11].InstallmentTry);
        Assert.Equal(11_000m, schedule.Rows[0].RemainingTry);
        Assert.Equal(780m, schedule.TotalInterestTry);
        Assert.Equal(12_780m, schedule.TotalPaymentTry);
    }

    // CB-3: bullet. 10 000 TRY, 2 % a month, 3 months: interest only (200) until the last month, which also repays the principal.
    [Fact]
    public void Bullet_Pays_Only_Interest_Until_The_Last_Month()
    {
        var schedule = Ok(Input(rate: 0.02m, term: 3, method: RepaymentMethod.Bullet));

        Assert.Equal([200m, 200m, 10_200m], schedule.Rows.Select(r => r.InstallmentTry));
        Assert.Equal([0m, 0m, 10_000m], schedule.Rows.Select(r => r.PrincipalTry));
        Assert.Equal([10_000m, 10_000m, 0m], schedule.Rows.Select(r => r.RemainingTry));
        Assert.Equal(600m, schedule.TotalInterestTry);
    }

    // CB-2: zero interest is valid; the annuity is the principal over the term.
    [Fact]
    public void Zero_Interest_Annuity_Is_The_Principal_Divided_By_The_Term()
    {
        var schedule = Ok(Input(principal: 1_200m, rate: 0m));

        Assert.All(schedule.Rows, r => Assert.Equal(100m, r.InstallmentTry));
        Assert.All(schedule.Rows, r => Assert.Equal(0m, r.InterestTry));
        Assert.Equal(0m, schedule.TotalInterestTry);
        Assert.Equal(0m, schedule.Rows[^1].RemainingTry);
    }

    // CB-2: an annual rate is nominal, one twelfth a month: 24 % a year is the same plan as 2 % a month.
    [Fact]
    public void An_Annual_Rate_Is_One_Twelfth_Per_Month()
    {
        var annual = Ok(Input(rate: 0.24m, period: RatePeriod.Annual));
        var monthly = Ok(Input(rate: 0.02m, period: RatePeriod.Monthly));

        Assert.Equal(0.02m, annual.MonthlyRate);
        Assert.Equal(monthly.Rows, annual.Rows);
        Assert.Equal(monthly.TotalPaymentTry, annual.TotalPaymentTry);
    }

    // PB-2 / BR-5: same input, same output.
    [Fact]
    public void The_Same_Input_Gives_The_Same_Schedule()
    {
        var input = Input(principal: 777.77m, rate: 0.0333m, term: 59);

        Assert.Equal(Ok(input).Rows, Ok(input).Rows);
    }

    // CB-4: every error at once, nothing silently corrected.
    [Fact]
    public void Invalid_Values_Are_Rejected_All_At_Once()
    {
        var codes = Codes(Input(principal: 0m, rate: 1.5m, term: 0));

        Assert.Equal(["principal:outOfRange", "rate:outOfRange", "term:outOfRange"], codes);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    public void The_Principal_Must_Be_Above_Zero(int principal) =>
        Assert.Equal(["principal:outOfRange"], Codes(Input(principal: principal)));

    [Fact]
    public void The_Principal_Is_Capped_At_One_Trillion() =>
        Assert.Equal(["principal:outOfRange"], Codes(Input(principal: 1_000_000_000_001m)));

    [Theory]
    [InlineData("-0.01")]
    [InlineData("1.01")]
    public void The_Rate_Must_Be_Between_Zero_And_One(string rate) =>
        Assert.Equal(["rate:outOfRange"], Codes(Input(rate: decimal.Parse(rate, System.Globalization.CultureInfo.InvariantCulture))));

    // The bounds themselves are valid (review O-3): a mutation of > into >= must fail here.
    [Fact]
    public void The_Bounds_Themselves_Are_Valid()
    {
        Assert.Empty(Codes(Input(principal: 1_000_000_000_000m, rate: 0.0001m, term: 1)));
        Assert.Empty(Codes(Input(principal: 0.000001m)));
        Assert.Empty(Codes(Input(rate: 1m, term: 1)));
        Assert.Empty(Codes(Input(rate: 0m)));
        Assert.Empty(Codes(Input(term: 360, rate: 0.0001m)));
    }

    // A large principal over the longest term: the residue stays far below the tolerance the sums are judged to.
    [Theory]
    [InlineData(RepaymentMethod.Annuity)]
    [InlineData(RepaymentMethod.EqualPrincipal)]
    [InlineData(RepaymentMethod.Bullet)]
    public void A_Trillion_Over_Thirty_Years_Still_Adds_Up(RepaymentMethod method)
    {
        var schedule = Ok(Input(principal: 999_999_999_999.99m, rate: 0.0001m, term: 360, method: method));

        Assert.Equal(0m, schedule.Rows[^1].RemainingTry);
        AssertSame(999_999_999_999.99m, schedule.Rows.Sum(r => r.PrincipalTry));
        AssertSame(999_999_999_999.99m + schedule.TotalInterestTry, schedule.TotalPaymentTry);
    }

    // CB-2: a zero rate means no interest, whatever the method.
    [Theory]
    [InlineData(RepaymentMethod.Annuity)]
    [InlineData(RepaymentMethod.EqualPrincipal)]
    [InlineData(RepaymentMethod.Bullet)]
    public void A_Zero_Rate_Costs_No_Interest_With_Any_Method(RepaymentMethod method)
    {
        var schedule = Ok(Input(principal: 12_000m, rate: 0m, method: method));

        Assert.Equal(0m, schedule.TotalInterestTry);
        Assert.Equal(12_000m, schedule.TotalPaymentTry);
        Assert.Equal(0m, schedule.Rows[^1].RemainingTry);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(361)]
    [InlineData(-5)]
    public void The_Term_Must_Be_Between_One_And_360_Months(int term) =>
        Assert.Equal(["term:outOfRange"], Codes(Input(term: term)));

    [Theory]
    [InlineData(1)]
    [InlineData(360)]
    public void The_Term_Bounds_Are_Valid_For_A_Small_Rate(int term) =>
        Assert.Equal(term, Ok(Input(rate: 0.001m, term: term)).Rows.Count);

    [Fact]
    public void More_Than_Six_Decimals_Are_Rejected_Not_Rounded() =>
        Assert.Equal(["principal:tooManyDecimals", "rate:tooManyDecimals"], Codes(Input(principal: 100.1234567m, rate: 0.0123456789m)));

    [Fact]
    public void An_Unknown_Method_Or_Period_Is_Out_Of_Range() =>
        Assert.Equal(["method:outOfRange", "ratePeriod:outOfRange"], Codes(Input(period: (RatePeriod)99, method: (RepaymentMethod)99)));

    // CB-4: a valid input whose figures do not fit a decimal is refused, not thrown.
    [Fact]
    public void A_Result_That_Does_Not_Fit_A_Decimal_Is_Refused()
    {
        var result = LoanEngine.Schedule(Input(principal: 1_000_000_000_000m, rate: 1m, term: 360));

        Assert.False(result.IsSuccess);
        Assert.Equal([new ValidationError("result", ValidationCodes.ResultTooLarge)], result.Errors);
    }
}
