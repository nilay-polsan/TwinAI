using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Twin.Application;
using Twin.Infrastructure.Persistence;

namespace Twin.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "TwinDb";

    /// <summary>Registers PostgreSQL persistence, the scenario repository and the identity stores.</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException(
                $"Connection string '{ConnectionStringName}' is not configured (ConnectionStrings__{ConnectionStringName}).");

        services.AddDbContext<TwinDbContext>(o => o.UseNpgsql(connectionString));
        services.AddScoped<IScenarioRepository, ScenarioRepository>();
        services.AddScoped<ILoanScenarioRepository, LoanScenarioRepository>();
        // Spec 0009: no real provider is chosen yet (ADR 0003), so the offline fake answers.
        // Spec 0016: the one fake instance answers both the single-scenario and the comparison port.
        services.AddSingleton<Assistant.FakeAssistantClient>();
        services.AddSingleton<IAssistantClient>(sp => sp.GetRequiredService<Assistant.FakeAssistantClient>());
        services.AddSingleton<IComparisonAssistantClient>(sp => sp.GetRequiredService<Assistant.FakeAssistantClient>());
        services
            .AddIdentityCore<IdentityUser>(o =>
            {
                o.Password.RequiredLength = 12;
                o.Password.RequireNonAlphanumeric = false;
                // Spec 0005: 5 wrong passwords lock the account for 15 minutes (it then unlocks by itself).
                o.Lockout.AllowedForNewUsers = true;
                o.Lockout.MaxFailedAccessAttempts = 5;
                o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddEntityFrameworkStores<TwinDbContext>();
        return services;
    }

    /// <summary>
    /// Applies migrations when <c>Database:MigrateOnStartup</c> is true, then seeds the single administrator account
    /// from <c>TWIN_SEED_ADMIN_USERNAME</c> / <c>TWIN_SEED_ADMIN_PASSWORD</c> when both are set.
    /// </summary>
    public static async Task InitializeDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Twin.Infrastructure.Startup");

        if (configuration.GetValue<bool>("Database:MigrateOnStartup"))
        {
            await scope.ServiceProvider.GetRequiredService<TwinDbContext>().Database.MigrateAsync(cancellationToken);
        }

        await AdminSeeder.SeedAsync(
            scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>(),
            configuration["TWIN_SEED_ADMIN_USERNAME"],
            configuration["TWIN_SEED_ADMIN_PASSWORD"],
            logger);
    }
}

internal static class AdminSeeder
{
    public static async Task SeedAsync(UserManager<IdentityUser> users, string? username, string? password, ILogger logger)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
        {
            logger.LogWarning("No administrator seeded: TWIN_SEED_ADMIN_USERNAME / TWIN_SEED_ADMIN_PASSWORD are not set, so nobody can sign in.");
            return;
        }

        var existing = await users.FindByNameAsync(username);
        if (existing is not null)
        {
            // An account created before the lockout policy has lockout switched off; the policy covers it too.
            if (!existing.LockoutEnabled)
            {
                await users.SetLockoutEnabledAsync(existing, true);
            }

            return;
        }

        var result = await users.CreateAsync(new IdentityUser(username), password);
        if (!result.Succeeded)
        {
            // Codes only: never log the password or the attempted value.
            throw new InvalidOperationException(
                "The administrator account could not be seeded: " + string.Join(", ", result.Errors.Select(e => e.Code)));
        }

        logger.LogInformation("Administrator account seeded.");
    }
}
