namespace Twin.Simulation;

/// <summary>One month of a repayment schedule. Unrounded: rounding is for display only (docs/conventions.md).</summary>
public sealed record LoanRow(int Month, decimal InstallmentTry, decimal InterestTry, decimal PrincipalTry, decimal RemainingTry);

/// <summary>A repayment schedule with its totals; <see cref="MonthlyRate"/> is the monthly ratio the rows were computed with.</summary>
public sealed record LoanSchedule(decimal MonthlyRate, IReadOnlyList<LoanRow> Rows, decimal TotalInterestTry, decimal TotalPaymentTry)
{
    /// <summary>What <see cref="MonthlyRate"/> compounds to over a year, (1 + monthly rate)^12 - 1 (spec 0053, BR-15).</summary>
    public decimal EffectiveAnnualRate => LoanYearly.EffectiveAnnualRate(MonthlyRate);

    /// <summary>The rows in blocks of twelve months; the years add up to the totals exactly (spec 0053, BR-15).</summary>
    public IReadOnlyList<LoanYear> Yearly => LoanYearly.Of(Rows);
}
