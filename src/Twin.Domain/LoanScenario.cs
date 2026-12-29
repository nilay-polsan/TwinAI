namespace Twin.Domain;

/// <summary>
/// A saved set of loan inputs (spec 0082) that belongs to one user. Only the inputs are kept, never a result: the plan is recomputed
/// when the record is opened. The values are the canonical invariant text of the validated input (no rounding, no trailing zeros).
/// Only primitive values: the domain depends on nothing (docs/architecture.md, forbidden dependency 2).
/// </summary>
public sealed class LoanScenario
{
    public LoanScenario(
        Guid id,
        string ownerId,
        string name,
        DateTime createdUtc,
        DataSource source,
        string principalTry,
        string rate,
        string ratePeriod,
        string termMonths,
        string method,
        string interestKind,
        string? startDate)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ownerId);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(principalTry);
        ArgumentException.ThrowIfNullOrWhiteSpace(rate);
        ArgumentException.ThrowIfNullOrWhiteSpace(ratePeriod);
        ArgumentException.ThrowIfNullOrWhiteSpace(termMonths);
        ArgumentException.ThrowIfNullOrWhiteSpace(method);
        ArgumentException.ThrowIfNullOrWhiteSpace(interestKind);
        if (createdUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Creation time must be UTC.", nameof(createdUtc));
        }

        Id = id;
        OwnerId = ownerId;
        Name = name;
        CreatedUtc = createdUtc;
        Source = source;
        PrincipalTry = principalTry;
        Rate = rate;
        RatePeriod = ratePeriod;
        TermMonths = termMonths;
        Method = method;
        InterestKind = interestKind;
        StartDate = startDate;
    }

    public Guid Id { get; }

    /// <summary>The identity of the signed-in user the record belongs to; it never comes from a request body.</summary>
    public string OwnerId { get; }

    public string Name { get; }

    public DateTime CreatedUtc { get; }

    public DataSource Source { get; }

    public string PrincipalTry { get; }

    public string Rate { get; }

    public string RatePeriod { get; }

    public string TermMonths { get; }

    public string Method { get; }

    public string InterestKind { get; }

    public string? StartDate { get; }
}
