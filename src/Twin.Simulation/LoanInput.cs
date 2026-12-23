namespace Twin.Simulation;

/// <summary>Whether a rate is quoted per month or per year. A yearly rate is nominal: one twelfth a month (spec 0044, CB-2).</summary>
public enum RatePeriod
{
    Monthly,
    Annual,
}

/// <summary>How the loan is repaid (spec 0044, CB-3).</summary>
public enum RepaymentMethod
{
    /// <summary>The same instalment every month (annuity).</summary>
    Annuity,

    /// <summary>The same principal share every month; the instalment falls.</summary>
    EqualPrincipal,

    /// <summary>Interest only until the last month, which also repays the principal.</summary>
    Bullet,
}

/// <summary>How interest runs (spec 0058, BR-17).</summary>
public enum InterestKind
{
    /// <summary>The plan as it always was: interest each month on what is still owed (the default).</summary>
    Compound,

    /// <summary>Flat interest: every month's interest is the first principal times the monthly rate, whatever is left to repay.</summary>
    Simple,
}

/// <summary>
/// The parameters of one loan. The rate is a ratio (3 % is 0.03; percentages exist only in the user interface,
/// docs/conventions.md); the term is in months.
/// </summary>
/// <param name="PrincipalTry">Amount lent or borrowed, in TRY.</param>
/// <param name="Rate">Interest rate as a ratio, per <paramref name="RatePeriod"/>.</param>
/// <param name="RatePeriod">Whether <paramref name="Rate"/> is monthly or yearly.</param>
/// <param name="TermMonths">Number of monthly instalments.</param>
/// <param name="Method">Repayment method.</param>
/// <param name="Kind">How interest runs; <see cref="InterestKind.Compound"/> unless asked otherwise (spec 0058).</param>
public sealed record LoanInput(decimal PrincipalTry, decimal Rate, RatePeriod RatePeriod, int TermMonths, RepaymentMethod Method, InterestKind Kind = InterestKind.Compound);
