using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Twin.Infrastructure.Persistence;

/// <summary>Used only by <c>dotnet ef</c> to scaffold migrations; no connection is opened and no credentials are used.</summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<TwinDbContext>
{
    public TwinDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<TwinDbContext>().UseNpgsql("Host=design-time;Database=design-time").Options);
}
