using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Twin.Infrastructure.Persistence;

/// <summary>Persistence model: ASP.NET Core Identity tables plus saved scenarios (immutable snapshots, BR-6).</summary>
public sealed class TwinDbContext(DbContextOptions<TwinDbContext> options) : IdentityDbContext<IdentityUser>(options)
{
    /// <summary>Money columns hold up to 6 decimals: the engine's finest result (plan 0001 A-1); nothing is rounded on save.</summary>
    internal const string MoneyColumn = "numeric(38,6)";

    internal DbSet<ScenarioRecord> Scenarios => Set<ScenarioRecord>();

    internal DbSet<LoanScenarioRecord> LoanScenarios => Set<LoanScenarioRecord>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Spec 0082: a saved loan belongs to one user. The inputs are text (the canonical value text of the validated input), never numeric,
        // so nothing is rounded. OwnerId has the length of AspNetUsers.Id; the name is unique per owner, not globally.
        builder.Entity<LoanScenarioRecord>(e =>
        {
            e.ToTable("loan_scenarios");
            e.HasKey(s => s.Id);
            e.Property(s => s.OwnerId).HasMaxLength(450).IsRequired();
            e.Property(s => s.Name).HasMaxLength(100).IsRequired();
            e.Property(s => s.CreatedUtc).HasColumnType("timestamp with time zone");
            e.Property(s => s.Source).HasConversion<string>().HasMaxLength(16);
            e.Property(s => s.PrincipalTry).HasMaxLength(64).IsRequired();
            e.Property(s => s.Rate).HasMaxLength(64).IsRequired();
            e.Property(s => s.RatePeriod).HasMaxLength(16).IsRequired();
            e.Property(s => s.TermMonths).HasMaxLength(64).IsRequired();
            e.Property(s => s.Method).HasMaxLength(16).IsRequired();
            e.Property(s => s.InterestKind).HasMaxLength(16).IsRequired();
            e.Property(s => s.StartDate).HasMaxLength(10);
            e.HasIndex(s => new { s.OwnerId, s.Name }).IsUnique();
            e.HasIndex(s => new { s.OwnerId, s.CreatedUtc });
        });

        builder.Entity<ScenarioRecord>(e =>
        {
            e.ToTable("scenarios");
            e.HasKey(s => s.Id);
            e.Property(s => s.Name).HasMaxLength(100).IsRequired();
            e.HasIndex(s => s.Name).IsUnique();
            e.Property(s => s.CreatedUtc).HasColumnType("timestamp with time zone");
            e.Property(s => s.Source).HasConversion<string>().HasMaxLength(16);
            e.Property(s => s.InitialFundTry).HasColumnType(MoneyColumn);
            e.Property(s => s.MonthlyDuesTry).HasColumnType(MoneyColumn);
            e.Property(s => s.DuesIncreaseRate).HasColumnType(MoneyColumn);
            e.OwnsMany(s => s.Points, p =>
            {
                p.ToTable("scenario_points");
                p.WithOwner().HasForeignKey("ScenarioId");
                p.Property<int>("Id");
                p.HasKey("Id");
                p.Property(x => x.BaseFundSizeTry).HasColumnType(MoneyColumn);
                p.Property(x => x.ScenarioFundSizeTry).HasColumnType(MoneyColumn);
                p.Property(x => x.DifferenceTry).HasColumnType(MoneyColumn);
            });
        });
    }
}

internal sealed class ScenarioRecord
{
    public Guid Id { get; set; }

    public string Name { get; set; } = "";

    public DateTime CreatedUtc { get; set; }

    public Twin.Domain.DataSource Source { get; set; }

    public decimal InitialFundTry { get; set; }

    public int MemberCount { get; set; }

    public decimal MonthlyDuesTry { get; set; }

    public decimal DuesIncreaseRate { get; set; }

    public List<ScenarioPointRecord> Points { get; set; } = [];
}

internal sealed class ScenarioPointRecord
{
    public int Years { get; set; }

    public decimal BaseFundSizeTry { get; set; }

    public decimal ScenarioFundSizeTry { get; set; }

    public decimal DifferenceTry { get; set; }
}

internal sealed class LoanScenarioRecord
{
    public Guid Id { get; set; }

    public string OwnerId { get; set; } = "";

    public string Name { get; set; } = "";

    public DateTime CreatedUtc { get; set; }

    public Twin.Domain.DataSource Source { get; set; }

    public string PrincipalTry { get; set; } = "";

    public string Rate { get; set; } = "";

    public string RatePeriod { get; set; } = "";

    public string TermMonths { get; set; } = "";

    public string Method { get; set; } = "";

    public string InterestKind { get; set; } = "";

    public string? StartDate { get; set; }
}
