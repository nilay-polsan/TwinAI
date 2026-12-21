namespace Twin.Simulation;

/// <summary>One month of a repayment schedule. Unrounded: rounding is for display only (docs/conventions.md).</summary>
public sealed record LoanRow(int Month, decimal InstallmentTry, decimal InterestTry, decimal PrincipalTry, decimal RemainingTry);

/// <summary>A repayment schedule with its totals; <see cref="MonthlyRate"/> is the monthly ratio the rows were computed with.</summary>
public sealed record LoanSchedule(decimal MonthlyRate, IReadOnlyList<LoanRow> Rows, decimal TotalInterestTry, decimal TotalPaymentTry);
