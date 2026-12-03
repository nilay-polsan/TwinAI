using Twin.Application;
using Twin.Domain;

namespace Twin.Application.Tests;

internal sealed class InMemoryScenarioRepository : IScenarioRepository
{
    private readonly List<Scenario> _items = [];

    public int Count => _items.Count;

    public Task<bool> TryAddAsync(Scenario scenario, CancellationToken cancellationToken)
    {
        if (_items.Any(s => s.Name == scenario.Name))
        {
            return Task.FromResult(false);
        }

        _items.Add(scenario);
        return Task.FromResult(true);
    }

    public Task<IReadOnlyList<ScenarioSummary>> ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ScenarioSummary>>(
            _items.Select(s => new ScenarioSummary(s.Id, s.Name, s.CreatedUtc)).ToList());

    public Task<Scenario?> GetAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(_items.FirstOrDefault(s => s.Id == id));

    public int GetManyCalls { get; private set; }

    public Task<IReadOnlyList<Scenario>> GetManyAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken)
    {
        GetManyCalls++;
        return Task.FromResult<IReadOnlyList<Scenario>>(_items.Where(s => ids.Contains(s.Id)).Reverse().ToList());
    }
}

internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}
