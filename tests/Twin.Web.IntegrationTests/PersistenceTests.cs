using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Twin.Application;
using Twin.Domain;
using Twin.Infrastructure;

namespace Twin.Web.IntegrationTests;

[Collection(PostgresCollection.Name)]
[Trait("Category", "Integration")]
public class PersistenceTests(PostgresFixture postgres)
{
    private static readonly SimulationRequest Reference = new("100000000", "50000", "200", "0.20");

    private static ServiceProvider Build(string connectionString, string? adminUser = null, string? adminPassword = null)
    {
        var settings = new Dictionary<string, string?>
        {
            ["ConnectionStrings:TwinDb"] = connectionString,
            ["Database:MigrateOnStartup"] = "true",
            ["TWIN_SEED_ADMIN_USERNAME"] = adminUser,
            ["TWIN_SEED_ADMIN_PASSWORD"] = adminPassword,
        };
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddInfrastructure(configuration);
        return services.BuildServiceProvider();
    }

    private static SaveScenarioUseCase SaveUseCase(IServiceProvider scope) =>
        new(scope.GetRequiredService<IScenarioRepository>(), TimeProvider.System);

    private async Task<ServiceProvider> NewMigratedAsync(string? adminUser = null, string? adminPassword = null)
    {
        var provider = Build(await postgres.CreateDatabaseAsync(), adminUser, adminPassword);
        await provider.InitializeDatabaseAsync();
        return provider;
    }

    [Fact]
    public async Task Persistence_Saved_Scenario_Reopens_With_Exact_Figures_After_A_New_Connection()
    {
        // 199.99 x 1.1234 = 224.668766 per member: six decimals must survive storage (plan 0001 A-1, AC-10, AC-11).
        var request = new SimulationRequest("1234567.89", "3", "199.99", "0.1234");
        var connectionString = await postgres.CreateDatabaseAsync();
        Guid id;
        await using (var first = Build(connectionString))
        {
            await first.InitializeDatabaseAsync();
            await using var scope = first.CreateAsyncScope();
            var saved = await SaveUseCase(scope.ServiceProvider).ExecuteAsync(new SaveScenarioRequest("Hassasiyet", request), CancellationToken.None);
            Assert.True(saved.IsSuccess);
            id = saved.Value!.Id;
        }

        await using var second = Build(connectionString);
        await using var scope2 = second.CreateAsyncScope();
        var opened = await new ScenarioQueries(scope2.ServiceProvider.GetRequiredService<IScenarioRepository>()).OpenAsync(id, CancellationToken.None);
        var recomputed = new SimulateUseCase().Execute(request);

        Assert.True(opened.IsSuccess);
        Assert.Equal("Hassasiyet", opened.Value!.Name);
        Assert.Equal(DataSource.Synthetic, opened.Value.Source);
        Assert.Equal(DateTimeKind.Utc, opened.Value.CreatedUtc.Kind);
        Assert.Equal((1234567.89m, 3, 199.99m, 0.1234m),
            (opened.Value.InitialFundTry, opened.Value.MemberCount, opened.Value.MonthlyDuesTry, opened.Value.DuesIncreaseRate));
        Assert.Equal(recomputed.Value!.Points, opened.Value.Points);
    }

    [Fact]
    public async Task Persistence_Reference_Case_Round_Trips_The_Hand_Calculated_Figures()
    {
        await using var provider = await NewMigratedAsync();
        await using var scope = provider.CreateAsyncScope();
        var saved = await SaveUseCase(scope.ServiceProvider).ExecuteAsync(new SaveScenarioRequest("Referans", Reference), CancellationToken.None);

        var opened = await new ScenarioQueries(scope.ServiceProvider.GetRequiredService<IScenarioRepository>()).OpenAsync(saved.Value!.Id, CancellationToken.None);

        Assert.Equal([220_000_000m, 460_000_000m, 700_000_000m], opened.Value!.Points.Select(p => p.BaseFundSizeTry));
        Assert.Equal([244_000_000m, 532_000_000m, 820_000_000m], opened.Value.Points.Select(p => p.ScenarioFundSizeTry));
        Assert.Equal([24_000_000m, 72_000_000m, 120_000_000m], opened.Value.Points.Select(p => p.DifferenceTry));
    }

    [Fact]
    public async Task Persistence_Taken_Name_Is_Rejected_And_The_Original_Stays_Unchanged()
    {
        await using var provider = await NewMigratedAsync();
        await using var scope = provider.CreateAsyncScope();
        var save = SaveUseCase(scope.ServiceProvider);
        var first = await save.ExecuteAsync(new SaveScenarioRequest("Referans", Reference), CancellationToken.None);

        var second = await save.ExecuteAsync(new SaveScenarioRequest("Referans", Reference with { MemberCount = "1" }), CancellationToken.None);

        Assert.False(second.IsSuccess);
        Assert.Contains(second.Errors, e => e.Field == "name" && e.Code == InputErrorCodes.NameTaken);
        var queries = new ScenarioQueries(scope.ServiceProvider.GetRequiredService<IScenarioRepository>());
        Assert.Single(await queries.ListAsync(CancellationToken.None));
        Assert.Equal(50_000, (await queries.OpenAsync(first.Value!.Id, CancellationToken.None)).Value!.MemberCount);
    }

    [Fact]
    public async Task Persistence_Money_Columns_Are_Numeric_38_6()
    {
        var connectionString = await postgres.CreateDatabaseAsync();
        await using (var provider = Build(connectionString))
        {
            await provider.InitializeDatabaseAsync();
        }

        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            SELECT table_name || '.' || column_name || ':' || numeric_precision || ',' || numeric_scale
            FROM information_schema.columns
            WHERE table_schema = 'public' AND table_name IN ('scenarios', 'scenario_points') AND data_type = 'numeric'
            ORDER BY 1
            """;
        var columns = new List<string>();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            columns.Add(reader.GetString(0));
        }

        Assert.Equal(
            [
                "scenario_points.BaseFundSizeTry:38,6",
                "scenario_points.DifferenceTry:38,6",
                "scenario_points.ScenarioFundSizeTry:38,6",
                "scenarios.DuesIncreaseRate:38,6",
                "scenarios.InitialFundTry:38,6",
                "scenarios.MonthlyDuesTry:38,6",
            ],
            columns);
    }

    [Fact]
    public async Task Persistence_Admin_Is_Seeded_Once_And_Not_Without_Credentials()
    {
        await using var seeded = await NewMigratedAsync("admin", "Seed-Password-12345");
        await seeded.InitializeDatabaseAsync(); // second run must not duplicate or fail
        await using var scope = seeded.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var admin = await users.FindByNameAsync("admin");

        Assert.NotNull(admin);
        Assert.True(await users.CheckPasswordAsync(admin, "Seed-Password-12345"));
        Assert.False(await users.CheckPasswordAsync(admin, "wrong-password"));
        Assert.NotEqual("Seed-Password-12345", admin.PasswordHash);

        await using var empty = await NewMigratedAsync();
        await using var emptyScope = empty.CreateAsyncScope();
        Assert.Empty(emptyScope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>().Users);
    }
}
