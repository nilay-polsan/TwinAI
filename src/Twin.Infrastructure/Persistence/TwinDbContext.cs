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

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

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
