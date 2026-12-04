using Twin.Simulation;

namespace Twin.Application;

/// <summary>One scenario of a comparison; <see cref="DifferenceToReference"/> is null for the reference itself.</summary>
public sealed record ComparedScenario(ScenarioDetails Scenario, IReadOnlyList<DifferencePoint>? DifferenceToReference);

public sealed record ComparisonResult(Guid ReferenceId, IReadOnlyList<ComparedScenario> Scenarios);

/// <summary>
/// Compares 2-5 saved scenarios side by side. Read-only: it stores nothing and shows every saved figure as saved; the
/// cross-scenario difference comes from the engine (docs/architecture.md, forbidden dependency 5).
/// </summary>
public sealed class CompareScenariosUseCase(IScenarioRepository repository)
{
    public const int MinScenarios = 2;
    public const int MaxScenarios = 5;

    /// <param name="ids">The selected scenarios, in the order they are shown.</param>
    /// <param name="referenceId">The reference; the first selected when null.</param>
    public async Task<Result<ComparisonResult>> ExecuteAsync(IReadOnlyList<Guid> ids, Guid? referenceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(ids);

        var errors = ValidateSelection(ids, referenceId);
        if (errors.Count > 0)
        {
            return Result<ComparisonResult>.Failure(errors);
        }

        var found = (await repository.GetManyAsync(ids, cancellationToken)).ToDictionary(s => s.Id);
        if (ids.Any(id => !found.ContainsKey(id)))
        {
            return Result<ComparisonResult>.Failure([new ValidationError("ids", InputErrorCodes.NotFound)]);
        }

        var selected = ids.Select(id => ScenarioQueries.ToDetails(found[id])).ToList();
        var reference = referenceId ?? ids[0];
        var differences = ScenarioComparison.DifferencesToReference(
            selected.Select(s => (IReadOnlyList<FundPoint>)s.Points.Select(p => new FundPoint(p.Years, p.ScenarioFundSizeTry)).ToList()).ToList(),
            ids.ToList().IndexOf(reference));

        var compared = selected
            .Select((s, i) => new ComparedScenario(s, differences[i]))
            .ToList();
        return Result<ComparisonResult>.Success(new ComparisonResult(reference, compared));
    }

    private static List<ValidationError> ValidateSelection(IReadOnlyList<Guid> ids, Guid? referenceId)
    {
        var errors = new List<ValidationError>();
        if (ids.Count < MinScenarios)
        {
            errors.Add(new ValidationError("ids", InputErrorCodes.ComparisonTooFew));
        }
        else if (ids.Count > MaxScenarios)
        {
            errors.Add(new ValidationError("ids", InputErrorCodes.ComparisonTooMany));
        }

        if (ids.Distinct().Count() != ids.Count)
        {
            errors.Add(new ValidationError("ids", InputErrorCodes.ComparisonDuplicate));
        }

        if (referenceId is { } reference && !ids.Contains(reference))
        {
            errors.Add(new ValidationError("reference", InputErrorCodes.ReferenceNotSelected));
        }

        return errors;
    }
}
