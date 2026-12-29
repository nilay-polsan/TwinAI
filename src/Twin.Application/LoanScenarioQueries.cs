using Twin.Domain;
using Twin.Simulation;

namespace Twin.Application;

/// <summary>List, open and delete of saved loans (spec 0082). Everything is bound to the owner; another owner's record is as good as missing.</summary>
public sealed class LoanScenarioQueries(ILoanScenarioRepository repository)
{
    public Task<IReadOnlyList<LoanScenarioSummary>> ListAsync(string ownerId, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ownerId);
        return repository.ListAsync(ownerId, cancellationToken);
    }

    public async Task<Result<LoanScenarioDetails>> OpenAsync(string ownerId, Guid id, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ownerId);
        var scenario = await repository.GetAsync(ownerId, id, cancellationToken);
        return scenario is null
            ? Result<LoanScenarioDetails>.Failure([new ValidationError("id", InputErrorCodes.NotFound)])
            : Result<LoanScenarioDetails>.Success(ToDetails(scenario));
    }

    /// <summary>False when the owner has no such record (missing, or somebody else's).</summary>
    public Task<bool> DeleteAsync(string ownerId, Guid id, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ownerId);
        return repository.DeleteAsync(ownerId, id, cancellationToken);
    }

    internal static LoanScenarioDetails ToDetails(LoanScenario s) => new(
        s.Id,
        s.Name,
        s.CreatedUtc,
        s.Source,
        new LoanScenarioInput(s.PrincipalTry, s.Rate, s.RatePeriod, s.TermMonths, s.Method, s.InterestKind, s.StartDate));
}
