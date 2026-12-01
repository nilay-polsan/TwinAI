namespace Twin.Domain;

/// <summary>Fund size after <paramref name="Years"/> years: base, with the dues increase, and the difference.</summary>
public sealed record ScenarioPoint(int Years, decimal BaseFundSizeTry, decimal ScenarioFundSizeTry, decimal DifferenceTry);

/// <summary>
/// A saved, immutable assumption set and the projection computed from it (BR-6). A change is a new scenario.
/// Only primitive values: the domain depends on nothing (docs/architecture.md, forbidden dependency 2).
/// </summary>
public sealed class Scenario
{
    public Scenario(
        Guid id,
        string name,
        DateTime createdUtc,
        DataSource source,
        decimal initialFundTry,
        int memberCount,
        decimal monthlyDuesTry,
        decimal duesIncreaseRate,
        IReadOnlyList<ScenarioPoint> points)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(points);
        if (createdUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Creation time must be UTC.", nameof(createdUtc));
        }

        Id = id;
        Name = name;
        CreatedUtc = createdUtc;
        Source = source;
        InitialFundTry = initialFundTry;
        MemberCount = memberCount;
        MonthlyDuesTry = monthlyDuesTry;
        DuesIncreaseRate = duesIncreaseRate;
        Points = points;
    }

    public Guid Id { get; }

    public string Name { get; }

    public DateTime CreatedUtc { get; }

    public DataSource Source { get; }

    public decimal InitialFundTry { get; }

    public int MemberCount { get; }

    public decimal MonthlyDuesTry { get; }

    public decimal DuesIncreaseRate { get; }

    public IReadOnlyList<ScenarioPoint> Points { get; }
}
