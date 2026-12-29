using Twin.Domain;

namespace Twin.Application;

/// <summary>The seven plan inputs of a saved loan (spec 0082), as raw text like <see cref="LoanRequest"/>; there is no side (the screen has none, spec 0057).</summary>
public sealed record LoanScenarioInput(string? PrincipalTry, string? Rate, string? RatePeriod, string? TermMonths, string? Method, string? InterestKind = null, string? StartDate = null);

public sealed record SaveLoanScenarioRequest(string? Name, LoanScenarioInput? Input);

/// <summary>A saved loan as it is read back: the canonical input text and no plan.</summary>
public sealed record LoanScenarioDetails(Guid Id, string Name, DateTime CreatedUtc, DataSource Source, LoanScenarioInput Input);

public sealed record LoanScenarioSummary(Guid Id, string Name, DateTime CreatedUtc);

public enum LoanScenarioAddOutcome
{
    Added,
    NameTaken,
    LimitReached,
}

/// <summary>Port implemented by the infrastructure layer. Every operation is bound to one owner: another owner's record does not exist for it.</summary>
public interface ILoanScenarioRepository
{
    /// <summary>
    /// Stores the record unless the owner already holds <paramref name="maxPerOwner"/> records (<see cref="LoanScenarioAddOutcome.LimitReached"/>)
    /// or one with the same name (<see cref="LoanScenarioAddOutcome.NameTaken"/>); count and insert are one atomic step per owner.
    /// </summary>
    Task<LoanScenarioAddOutcome> TryAddAsync(LoanScenario scenario, int maxPerOwner, CancellationToken cancellationToken);

    Task<IReadOnlyList<LoanScenarioSummary>> ListAsync(string ownerId, CancellationToken cancellationToken);

    Task<LoanScenario?> GetAsync(string ownerId, Guid id, CancellationToken cancellationToken);

    /// <summary>Deletes the owner's record; false when there is none (missing, or another owner's).</summary>
    Task<bool> DeleteAsync(string ownerId, Guid id, CancellationToken cancellationToken);
}
