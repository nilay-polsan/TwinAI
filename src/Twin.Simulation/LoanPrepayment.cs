namespace Twin.Simulation;

/// <summary>What an extra payment changes in the rest of the plan (spec 0051, CB-1).</summary>
public enum PrepaymentEffect
{
    /// <summary>The instalment (or principal share) stays and the loan ends earlier; the last instalment is the smaller one that clears the balance.</summary>
    ShortenTerm,

    /// <summary>The term stays and the rest of the plan is worked out again on the lower balance.</summary>
    LowerInstallment,
}

/// <summary>One month of the plan after an extra payment. <see cref="ExtraPaymentTry"/> is the extra payment made at the end of that month (0 in the others); <see cref="RemainingTry"/> is the balance after it.</summary>
public sealed record PrepaymentRow(int Month, decimal InstallmentTry, decimal InterestTry, decimal PrincipalTry, decimal ExtraPaymentTry, decimal RemainingTry);

/// <summary>
/// The plan after one extra payment (spec 0051). <see cref="TotalPaymentTry"/> includes the extra payment; <see cref="InterestDifferenceTry"/> is the
/// original total interest minus the new one. <see cref="MonthsSaved"/> is how many months earlier the loan ends (0 when the term stays).
/// </summary>
public sealed record LoanPrepayment(
    decimal MonthlyRate,
    IReadOnlyList<PrepaymentRow> Rows,
    int MonthsSaved,
    decimal OriginalTotalInterestTry,
    decimal OriginalTotalPaymentTry,
    decimal TotalInterestTry,
    decimal TotalPaymentTry,
    decimal InterestDifferenceTry);

/// <summary>One extra payment (spec 0083): its amount, made at the end of <paramref name="Month"/> after that month's instalment.</summary>
public sealed record ExtraPayment(int Month, decimal AmountTry);
