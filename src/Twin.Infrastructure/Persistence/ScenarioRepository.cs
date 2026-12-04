using Microsoft.EntityFrameworkCore;
using Npgsql;
using Twin.Application;
using Twin.Domain;

namespace Twin.Infrastructure.Persistence;

internal sealed class ScenarioRepository(TwinDbContext db) : IScenarioRepository
{
    public async Task<bool> TryAddAsync(Scenario scenario, CancellationToken cancellationToken)
    {
        db.Scenarios.Add(new ScenarioRecord
        {
            Id = scenario.Id,
            Name = scenario.Name,
            CreatedUtc = scenario.CreatedUtc,
            Source = scenario.Source,
            InitialFundTry = scenario.InitialFundTry,
            MemberCount = scenario.MemberCount,
            MonthlyDuesTry = scenario.MonthlyDuesTry,
            DuesIncreaseRate = scenario.DuesIncreaseRate,
            Points = scenario.Points
                .Select(p => new ScenarioPointRecord
                {
                    Years = p.Years,
                    BaseFundSizeTry = p.BaseFundSizeTry,
                    ScenarioFundSizeTry = p.ScenarioFundSizeTry,
                    DifferenceTry = p.DifferenceTry,
                })
                .ToList(),
        });

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            db.ChangeTracker.Clear();
            return false;
        }
    }

    public async Task<IReadOnlyList<ScenarioSummary>> ListAsync(CancellationToken cancellationToken) =>
        await db.Scenarios
            .AsNoTracking()
            .OrderByDescending(s => s.CreatedUtc)
            .Select(s => new ScenarioSummary(s.Id, s.Name, s.CreatedUtc))
            .ToListAsync(cancellationToken);

    public async Task<Scenario?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var r = await db.Scenarios.AsNoTracking().Include(s => s.Points).SingleOrDefaultAsync(s => s.Id == id, cancellationToken);
        return r is null ? null : ToScenario(r);
    }

    public async Task<IReadOnlyList<Scenario>> GetManyAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken)
    {
        var wanted = ids.ToArray();
        var records = await db.Scenarios.AsNoTracking().Include(s => s.Points).Where(s => wanted.Contains(s.Id)).ToListAsync(cancellationToken);
        return records.Select(ToScenario).ToList();
    }

    private static Scenario ToScenario(ScenarioRecord r) =>
        new(
            r.Id,
            r.Name,
            DateTime.SpecifyKind(r.CreatedUtc, DateTimeKind.Utc),
            r.Source,
            r.InitialFundTry,
            r.MemberCount,
            r.MonthlyDuesTry,
            r.DuesIncreaseRate,
            r.Points.OrderBy(p => p.Years).Select(p => new ScenarioPoint(p.Years, p.BaseFundSizeTry, p.ScenarioFundSizeTry, p.DifferenceTry)).ToList());
}
