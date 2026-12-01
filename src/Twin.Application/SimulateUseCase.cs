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
        var parsed = InputParser.Parse(request);
        if (!parsed.IsSuccess)
        {
            return new Computation(parsed.Errors, null, null);
        }

        var run = ProjectionEngine.Run(parsed.Value!);
        return run.IsSuccess
            ? new Computation([], parsed.Value, run.Value)
            : new Computation(run.Errors, null, null);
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
