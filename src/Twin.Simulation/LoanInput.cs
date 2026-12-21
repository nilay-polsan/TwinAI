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

/// <summary>
/// The parameters of one loan. The rate is a ratio (3 % is 0.03; percentages exist only in the user interface,
/// docs/conventions.md); the term is in months.
/// </summary>
/// <param name="PrincipalTry">Amount lent or borrowed, in TRY.</param>
/// <param name="Rate">Interest rate as a ratio, per <paramref name="RatePeriod"/>.</param>
/// <param name="RatePeriod">Whether <paramref name="Rate"/> is monthly or yearly.</param>
/// <param name="TermMonths">Number of monthly instalments.</param>
/// <param name="Method">Repayment method.</param>
public sealed record LoanInput(decimal PrincipalTry, decimal Rate, RatePeriod RatePeriod, int TermMonths, RepaymentMethod Method);
