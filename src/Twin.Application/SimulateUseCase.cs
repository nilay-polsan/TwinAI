using Twin.Domain;
using Twin.Simulation;

namespace Twin.Application;

/// <summary>Runs the engine for a user request. All figures come from <see cref="ProjectionEngine"/> (domain invariant).</summary>
public sealed class SimulateUseCase
{
    public Result<SimulationResponse> Execute(SimulationRequest request)
    {
        var computed = Compute(request);
        return computed.IsSuccess
            ? Result<SimulationResponse>.Success(new SimulationResponse(DataSource.Synthetic, computed.Value.Projection.Points.Select(ToResult).ToList()))
            : Result<SimulationResponse>.Failure(computed.Errors);
    }

    internal static Computation Compute(SimulationRequest request)
    {
        var (input, parseErrors) = InputParser.ParseAll(request);

        // The engine judges the fields that did parse, even when another field did not (all errors at once). A field
        // that failed to parse holds a placeholder, so any engine error about it is dropped.
        var run = ProjectionEngine.Run(input);
        var failedFields = parseErrors.Select(e => e.Field).ToHashSet();
        var engineErrors = run.IsSuccess ? [] : run.Errors.Where(e => !failedFields.Contains(e.Field)).ToList();

        IReadOnlyList<ValidationError> errors = [.. parseErrors, .. engineErrors];
        return errors.Count == 0
            ? new Computation([], input, run.Value)
            : new Computation(errors, null, null);
    }

    internal static PointResult ToResult(ProjectionPoint p) =>
        new(p.Years, p.BaseFundSizeTry, p.ScenarioFundSizeTry, p.DifferenceTry);

    /// <summary>The parsed input and its projection, or the errors that stopped the computation.</summary>
    internal sealed record Computation(IReadOnlyList<ValidationError> Errors, SimulationInput? Input, Projection? Projection)
    {
        public bool IsSuccess => Errors.Count == 0;

        public (SimulationInput Input, Projection Projection) Value => (Input!, Projection!);
    }
}
