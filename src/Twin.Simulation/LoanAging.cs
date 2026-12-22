namespace Twin.Simulation;

/// <summary>The age bands of an overdue instalment, by days late (spec 0046, CB-3). A month counts 30 days; an instalment due in the month "today" is <see cref="Current"/>.</summary>
public enum AgingBand
{
    Current,
    Days1To30,
    Days31To60,
    Days61To90,
    Over90,
}

/// <summary>
/// The unpaid part of the instalments that fall in one band, and how many instalments that is (a part-paid instalment counts once).
/// <see cref="LateInterestTry"/> is the late interest those unpaid parts have run up (spec 0052); it is null when no late rate was asked for.
/// </summary>
public sealed record AgingBucket(AgingBand Band, decimal OverdueTry, int InstallmentCount, decimal? LateInterestTry = null);

/// <summary>An optional late-interest rate (spec 0052): a ratio per month or per year (a yearly rate is nominal, one twelfth a month, as in BR-11).</summary>
public sealed record LateInterestRate(decimal Rate, RatePeriod Period);

/// <summary>
/// The age of the unpaid instalments of a loan at a given month (spec 0046). <see cref="Buckets"/> always holds the five bands in age order.
/// <see cref="TotalOverdueTry"/> is every due and unpaid instalment, the current band included; <see cref="NotYetDueTry"/> is what falls due after the month;
/// <see cref="RemainingPrincipalTry"/> is the plan's own balance at the month (it does not move with the payments).
/// With a late rate (spec 0052, BR-14) <see cref="TotalLateInterestTry"/> is the interest on the overdue parts and <see cref="TotalDueWithLateInterestTry"/> is
/// <see cref="TotalOverdueTry"/> plus it; both are null when no late rate was asked for.
/// </summary>
public sealed record LoanAging(
    IReadOnlyList<AgingBucket> Buckets,
    decimal TotalOverdueTry,
    decimal NotYetDueTry,
    decimal RemainingPrincipalTry,
    decimal? TotalLateInterestTry = null,
    decimal? TotalDueWithLateInterestTry = null);
