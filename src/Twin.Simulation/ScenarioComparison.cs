namespace Twin.Simulation;

/// <summary>A scenario's fund size at one horizon, as saved (the only figure the comparison reads).</summary>
public sealed record FundPoint(int Years, decimal ScenarioFundSizeTry);

/// <summary>Scenario fund size minus the reference scenario's at one horizon (negative: smaller than the reference).</summary>
public sealed record DifferencePoint(int Years, decimal DifferenceTry);

/// <summary>
/// Cross-scenario difference: the formula lives here, never in the client or the application layer
/// (docs/architecture.md, forbidden dependency 5). Pure: same input, same output.
/// </summary>
public static class ScenarioComparison
{
    /// <summary>
    /// For every scenario its difference to the reference: <c>other − reference</c> per horizon, in the input order.
    /// The reference itself has none (null). A decimal subtraction is exact, so no kuruş is lost.
    /// </summary>
    /// <param name="scenarios">Each scenario's fund points; every scenario must carry the same horizons.</param>
    /// <param name="referenceIndex">Index of the reference within <paramref name="scenarios"/>.</param>
    public static IReadOnlyList<IReadOnlyList<DifferencePoint>?> DifferencesToReference(
        IReadOnlyList<IReadOnlyList<FundPoint>> scenarios,
        int referenceIndex)
    {
        ArgumentNullException.ThrowIfNull(scenarios);
        ArgumentOutOfRangeException.ThrowIfNegative(referenceIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(referenceIndex, scenarios.Count);

        var reference = scenarios[referenceIndex];
        var result = new List<IReadOnlyList<DifferencePoint>?>(scenarios.Count);
        for (var i = 0; i < scenarios.Count; i++)
        {
            result.Add(i == referenceIndex ? null : Difference(reference, scenarios[i]));
        }

        return result;
    }

    private static List<DifferencePoint> Difference(IReadOnlyList<FundPoint> reference, IReadOnlyList<FundPoint> other)
    {
        if (reference.Count != other.Count)
        {
            throw new ArgumentException("Scenarios must carry the same horizons.", nameof(other));
        }

        var points = new List<DifferencePoint>(other.Count);
        for (var i = 0; i < other.Count; i++)
        {
            if (reference[i].Years != other[i].Years)
            {
                throw new ArgumentException("Scenarios must carry the same horizons.", nameof(other));
            }

            points.Add(new DifferencePoint(other[i].Years, other[i].ScenarioFundSizeTry - reference[i].ScenarioFundSizeTry));
        }

        return points;
    }
}
