using Microsoft.EntityFrameworkCore;
using Npgsql;
using Twin.Application;
using Twin.Domain;

namespace Twin.Infrastructure.Persistence;

/// <summary>Saved loans (spec 0082). Every query carries the owner; nothing here logs a name, a value or an owner.</summary>
internal sealed class LoanScenarioRepository(TwinDbContext db) : ILoanScenarioRepository
{
    public async Task<LoanScenarioAddOutcome> TryAddAsync(LoanScenario scenario, int maxPerOwner, CancellationToken cancellationToken)
    {
        // Count and insert are one step per owner: a transaction-scoped advisory lock on the owner serializes that owner's concurrent saves
        // (two saves cannot both read 49 and both insert), it is released with the transaction, and other owners are not held up.
        // A hash collision of two owners only makes them wait for each other; it cannot let the limit be exceeded.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtext({scenario.OwnerId}))", cancellationToken);

        if (await db.LoanScenarios.CountAsync(s => s.OwnerId == scenario.OwnerId, cancellationToken) >= maxPerOwner)
        {
            return LoanScenarioAddOutcome.LimitReached;
        }

        // The ordinary duplicate is answered here, under the same lock, so it never reaches the unique index: that error is logged by the
        // framework as an Error and, when the connection string carries "Include Error Detail", its text holds the name and the owner (review M-1).
        // The owner's saves are serialized by the lock, so the catch below stays only as a safety net.
        if (await db.LoanScenarios.AnyAsync(s => s.OwnerId == scenario.OwnerId && s.Name == scenario.Name, cancellationToken))
        {
            return LoanScenarioAddOutcome.NameTaken;
        }

        db.LoanScenarios.Add(new LoanScenarioRecord
        {
            Id = scenario.Id,
            OwnerId = scenario.OwnerId,
            Name = scenario.Name,
            CreatedUtc = scenario.CreatedUtc,
            Source = scenario.Source,
            PrincipalTry = scenario.PrincipalTry,
            Rate = scenario.Rate,
            RatePeriod = scenario.RatePeriod,
            TermMonths = scenario.TermMonths,
            Method = scenario.Method,
            InterestKind = scenario.InterestKind,
            StartDate = scenario.StartDate,
        });

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return LoanScenarioAddOutcome.Added;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            db.ChangeTracker.Clear();
            return LoanScenarioAddOutcome.NameTaken;
        }
    }

    public async Task<IReadOnlyList<LoanScenarioSummary>> ListAsync(string ownerId, CancellationToken cancellationToken) =>
        await db.LoanScenarios
            .AsNoTracking()
            .Where(s => s.OwnerId == ownerId)
            .OrderByDescending(s => s.CreatedUtc)
            .ThenByDescending(s => s.Id)
            .Select(s => new LoanScenarioSummary(s.Id, s.Name, s.CreatedUtc))
            .ToListAsync(cancellationToken);

    public async Task<LoanScenario?> GetAsync(string ownerId, Guid id, CancellationToken cancellationToken)
    {
        var r = await db.LoanScenarios.AsNoTracking().SingleOrDefaultAsync(s => s.OwnerId == ownerId && s.Id == id, cancellationToken);
        return r is null
            ? null
            : new LoanScenario(r.Id, r.OwnerId, r.Name, DateTime.SpecifyKind(r.CreatedUtc, DateTimeKind.Utc), r.Source, r.PrincipalTry, r.Rate, r.RatePeriod, r.TermMonths, r.Method, r.InterestKind, r.StartDate);
    }

    public async Task<bool> DeleteAsync(string ownerId, Guid id, CancellationToken cancellationToken) =>
        await db.LoanScenarios.Where(s => s.OwnerId == ownerId && s.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;
}
