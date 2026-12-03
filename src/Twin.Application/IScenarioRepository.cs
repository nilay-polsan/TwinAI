using Twin.Domain;

namespace Twin.Application;

/// <summary>Port implemented by the infrastructure layer.</summary>
public interface IScenarioRepository
{
    /// <summary>Stores the scenario; returns false (storing nothing) when a scenario with the same name exists.</summary>
    Task<bool> TryAddAsync(Scenario scenario, CancellationToken cancellationToken);

    Task<IReadOnlyList<ScenarioSummary>> ListAsync(CancellationToken cancellationToken);

    Task<Scenario?> GetAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>One query for several scenarios; unknown ids are simply absent, the order is unspecified.</summary>
    Task<IReadOnlyList<Scenario>> GetManyAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);
}

public sealed record ScenarioSummary(Guid Id, string Name, DateTime CreatedUtc);
