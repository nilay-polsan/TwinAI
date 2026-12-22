namespace Twin.Simulation;

/// <summary>
/// One block of up to twelve months of a schedule (spec 0053): the sums of its rows, and the balance after its last row.
/// <see cref="Months"/> is below 12 only for the last year of a term that is not a whole number of years. Unrounded.
/// </summary>
public sealed record LoanYear(int Year, int Months, decimal InterestTry, decimal PrincipalTry, decimal PaymentTry, decimal EndingBalanceTry);

/// <summary>
/// The yearly view of a schedule and its effective yearly rate (spec 0053, BR-15). Only <c>decimal</c>: the power is twelve
/// multiplications, never <c>Math.Pow</c> (docs/conventions.md).
/// </summary>
internal static class LoanYearly
{
    private const int MonthsPerYear = 12;

    /// <summary>(1 + monthly rate)^12 - 1: what a monthly rate compounds to over a year. No interest is no effective rate.</summary>
    public static decimal EffectiveAnnualRate(decimal monthlyRate)
    {
        var growth = 1m;
        for (var i = 0; i < MonthsPerYear; i++)
        {
            growth *= 1m + monthlyRate;
        }

        return growth - 1m;
    }

    /// <summary>
    /// The rows in blocks of twelve. A year's sums are taken off the running totals at its last row (the totals are built row by row in
    /// the order <see cref="LoanEngine"/> builds them), so the years add up to the plan's totals exactly: summing each block on its own would
    /// leave a ~1e-24 residue of the 28-digit decimal. A year therefore equals the sum of its rows up to that residue.
    /// </summary>
    public static IReadOnlyList<LoanYear> Of(IReadOnlyList<LoanRow> rows)
    {
        var years = new List<LoanYear>((rows.Count + MonthsPerYear - 1) / MonthsPerYear);
        decimal interest = 0m;
        decimal principal = 0m;
        decimal payment = 0m;
        decimal priorInterest = 0m;
        decimal priorPrincipal = 0m;
        decimal priorPayment = 0m;

        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            interest += row.InterestTry;
            principal += row.PrincipalTry;
            payment += row.InstallmentTry;

            var endOfYear = (i + 1) % MonthsPerYear == 0 || i == rows.Count - 1;
            if (!endOfYear)
            {
                continue;
            }

            years.Add(new LoanYear(
                years.Count + 1,
                i + 1 - years.Count * MonthsPerYear,
                interest - priorInterest,
                principal - priorPrincipal,
                payment - priorPayment,
                row.RemainingTry));
            priorInterest = interest;
            priorPrincipal = principal;
            priorPayment = payment;
        }

        return years;
    }
}
