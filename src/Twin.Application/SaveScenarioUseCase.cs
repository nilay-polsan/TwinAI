using Twin.Domain;
using Twin.Simulation;

namespace Twin.Application;

/// <summary>
/// Saves a scenario. The projection is recomputed here from the inputs, never taken from the client,
/// and stored as an immutable snapshot (BR-6). An existing name is never overwritten.
/// </summary>
public sealed class SaveScenarioUseCase(IScenarioRepository repository, TimeProvider clock)
{
    public async Task<Result<ScenarioDetails>> ExecuteAsync(SaveScenarioRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var name = ScenarioNameRules.Normalize(request.Name);
        var computed = SimulateUseCase.Compute(request.Input);

        var errors = new List<ValidationError>();
        errors.AddRange(name.Errors);
        errors.AddRange(computed.Errors);
        if (errors.Count > 0)
        {
            return Result<ScenarioDetails>.Failure(errors);
        }

        var (input, projection) = computed.Value;
        var scenario = new Scenario(
            Guid.NewGuid(),
            name.Value!,
            TruncateToMicroseconds(clock.GetUtcNow().UtcDateTime),
            DataSource.Synthetic,
            input.InitialFundTry,
            input.MemberCount,
            input.MonthlyDuesTry,
            input.DuesIncreaseRate,
            projection.Points.Select(p => new ScenarioPoint(p.Years, p.BaseFundSizeTry, p.ScenarioFundSizeTry, p.DifferenceTry)).ToList());

        return await repository.TryAddAsync(scenario, cancellationToken)
            ? Result<ScenarioDetails>.Success(ScenarioQueries.ToDetails(scenario))
            : Result<ScenarioDetails>.Failure([new ValidationError("name", InputErrorCodes.NameTaken)]);
    }

    /// <summary>
    /// The store keeps microseconds; truncating here makes the saved snapshot and what is read back identical (AC-10).
    /// </summary>
    private static DateTime TruncateToMicroseconds(DateTime utc) =>
        new(utc.Ticks - (utc.Ticks % (TimeSpan.TicksPerMillisecond / 1000)), DateTimeKind.Utc);
}
