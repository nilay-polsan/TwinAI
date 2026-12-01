namespace Twin.Simulation;

/// <summary>Fund size after <paramref name="Years"/> years: without the dues increase (base), with it, and the difference.</summary>
public sealed record ProjectionPoint(
    int Years,
    decimal BaseFundSizeTry,
    decimal ScenarioFundSizeTry,
    decimal DifferenceTry);

/// <summary>An assumption-based projection, not a forecast (docs/domain.md, BR-8).</summary>
public sealed record Projection(IReadOnlyList<ProjectionPoint> Points);
