using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Twin.Application;
using Twin.Domain;
using Twin.Infrastructure;
using Twin.Infrastructure.Persistence;

namespace Twin.Web.IntegrationTests;

/// <summary>Spec 0082: the loan_scenarios table, its migration (clean and existing database, rollback) and the atomic per-user limit.</summary>
[Collection(PostgresCollection.Name)]
[Trait("Category", "Integration")]
public class LoanScenarioPersistenceTests(PostgresFixture postgres)
{
    private const string InitialMigration = "20261201110443_InitialCreate";

    private static ServiceProvider Build(string connectionString)
    {
        var settings = new Dictionary<string, string?> { ["ConnectionStrings:TwinDb"] = connectionString, ["Database:MigrateOnStartup"] = "true" };
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddInfrastructure(configuration);
        return services.BuildServiceProvider();
    }

    private static async Task<List<string>> ColumnsAsync(string connectionString, string table)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT column_name || ':' || data_type || ':' || COALESCE(character_maximum_length::text, '') || ':' || is_nullable FROM information_schema.columns WHERE table_schema = 'public' AND table_name = @t ORDER BY 1";
        cmd.Parameters.AddWithValue("t", table);
        var columns = new List<string>();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            columns.Add(reader.GetString(0));
        }

        return columns;
    }

    private static async Task<long> ScalarAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = sql;
        return Convert.ToInt64(await cmd.ExecuteScalarAsync());
    }

    private static LoanScenario NewScenario(string owner, string name) =>
        new(Guid.NewGuid(), owner, name, DateTime.UtcNow, DataSource.Synthetic, "100000", "0.03", "monthly", "12", "annuity", "compound", null);

    [Fact]
    public async Task Migration_On_A_Clean_Database_Creates_The_Table_With_Text_Inputs_And_The_Owner_Name_Index()
    {
        var connectionString = await postgres.CreateDatabaseAsync();
        await using (var provider = Build(connectionString))
        {
            await using var scope = provider.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<TwinDbContext>().Database.MigrateAsync();
        }

        Assert.Equal(
            [
                "CreatedUtc:timestamp with time zone::NO",
                "Id:uuid::NO",
                "InterestKind:character varying:16:NO",
                "Method:character varying:16:NO",
                "Name:character varying:100:NO",
                "OwnerId:character varying:450:NO",
                "PrincipalTry:character varying:64:NO",
                "Rate:character varying:64:NO",
                "RatePeriod:character varying:16:NO",
                "Source:character varying:16:NO",
                "StartDate:character varying:10:YES",
                "TermMonths:character varying:64:NO",
            ],
            await ColumnsAsync(connectionString, "loan_scenarios"));
        Assert.Equal(1, await ScalarAsync(connectionString,
            "SELECT count(*) FROM pg_indexes WHERE tablename = 'loan_scenarios' AND indexdef LIKE 'CREATE UNIQUE INDEX%(\"OwnerId\", \"Name\")%'"));
    }

    [Fact]
    public async Task Migration_On_An_Existing_Database_Keeps_Its_Data_And_Down_Removes_Only_The_New_Table()
    {
        var connectionString = await postgres.CreateDatabaseAsync();
        await using var provider = Build(connectionString);
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TwinDbContext>();
        var migrator = db.GetService<IMigrator>();

        // The database as it was before this spec: first migration only, with a user and a Simulation scenario in it.
        await migrator.MigrateAsync(InitialMigration);
        Assert.Equal(0, await ScalarAsync(connectionString, "SELECT count(*) FROM information_schema.tables WHERE table_name = 'loan_scenarios'"));
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        Assert.True((await users.CreateAsync(new IdentityUser("eski"), "Old-Password-12345")).Succeeded);
        var save = new SaveScenarioUseCase(scope.ServiceProvider.GetRequiredService<IScenarioRepository>(), TimeProvider.System);
        Assert.True((await save.ExecuteAsync(new SaveScenarioRequest("Eski senaryo", new SimulationRequest("1000", "10", "5", "0.1")), CancellationToken.None)).IsSuccess);

        await migrator.MigrateAsync();

        Assert.Equal(1, await ScalarAsync(connectionString, "SELECT count(*) FROM information_schema.tables WHERE table_name = 'loan_scenarios'"));
        Assert.Equal(1, await ScalarAsync(connectionString, "SELECT count(*) FROM \"AspNetUsers\""));
        Assert.Equal(1, await ScalarAsync(connectionString, "SELECT count(*) FROM scenarios"));

        await migrator.MigrateAsync(InitialMigration);

        Assert.Equal(0, await ScalarAsync(connectionString, "SELECT count(*) FROM information_schema.tables WHERE table_name = 'loan_scenarios'"));
        Assert.Equal(1, await ScalarAsync(connectionString, "SELECT count(*) FROM \"AspNetUsers\""));
        Assert.Equal(1, await ScalarAsync(connectionString, "SELECT count(*) FROM scenarios"));
        await migrator.MigrateAsync();
        Assert.Equal(1, await ScalarAsync(connectionString, "SELECT count(*) FROM information_schema.tables WHERE table_name = 'loan_scenarios'"));
    }

    [Fact]
    public async Task Concurrent_Adds_Of_One_Owner_Never_Exceed_The_Limit_And_Other_Owners_Are_Not_Counted()
    {
        var connectionString = await postgres.CreateDatabaseAsync();
        await using var provider = Build(connectionString);
        await provider.InitializeDatabaseAsync();
        const int limit = 5;

        // Each task has its own scope (its own context and connection), as separate requests do.
        var outcomes = await Task.WhenAll(Enumerable.Range(0, 20).Select(async i =>
        {
            await using var scope = provider.CreateAsyncScope();
            return await scope.ServiceProvider.GetRequiredService<ILoanScenarioRepository>().TryAddAsync(NewScenario("owner-a", $"Ad {i}"), limit, CancellationToken.None);
        }));

        Assert.Equal(limit, outcomes.Count(o => o == LoanScenarioAddOutcome.Added));
        Assert.Equal(20 - limit, outcomes.Count(o => o == LoanScenarioAddOutcome.LimitReached));
        Assert.Equal(limit, await ScalarAsync(connectionString, "SELECT count(*) FROM loan_scenarios WHERE \"OwnerId\" = 'owner-a'"));
        await using var other = provider.CreateAsyncScope();
        Assert.Equal(LoanScenarioAddOutcome.Added, await other.ServiceProvider.GetRequiredService<ILoanScenarioRepository>().TryAddAsync(NewScenario("owner-b", "Ad 0"), limit, CancellationToken.None));
    }

    [Fact]
    public async Task Concurrent_Adds_Of_One_Name_Store_One_And_Report_The_Others_As_Taken()
    {
        var connectionString = await postgres.CreateDatabaseAsync();
        await using var provider = Build(connectionString);
        await provider.InitializeDatabaseAsync();

        var outcomes = await Task.WhenAll(Enumerable.Range(0, 8).Select(async _ =>
        {
            await using var scope = provider.CreateAsyncScope();
            return await scope.ServiceProvider.GetRequiredService<ILoanScenarioRepository>().TryAddAsync(NewScenario("owner-a", "Aynı ad"), 50, CancellationToken.None);
        }));

        Assert.Equal(1, outcomes.Count(o => o == LoanScenarioAddOutcome.Added));
        Assert.Equal(7, outcomes.Count(o => o == LoanScenarioAddOutcome.NameTaken));
        Assert.Equal(1, await ScalarAsync(connectionString, "SELECT count(*) FROM loan_scenarios"));
    }

    [Fact]
    public async Task The_Stored_Row_Holds_The_Owner_The_Synthetic_Source_And_The_Input_Text_Unrounded()
    {
        var connectionString = await postgres.CreateDatabaseAsync();
        await using var provider = Build(connectionString);
        await provider.InitializeDatabaseAsync();
        var scenario = new LoanScenario(Guid.NewGuid(), "owner-a", "Ham", DateTime.UtcNow, DataSource.Synthetic, "1234567.123456", "0.123456", "annual", "360", "bullet", "simple", "2026-12-31");
        await using (var scope = provider.CreateAsyncScope())
        {
            Assert.Equal(LoanScenarioAddOutcome.Added, await scope.ServiceProvider.GetRequiredService<ILoanScenarioRepository>().TryAddAsync(scenario, 50, CancellationToken.None));
        }

        await using var read = provider.CreateAsyncScope();
        var back = await read.ServiceProvider.GetRequiredService<ILoanScenarioRepository>().GetAsync("owner-a", scenario.Id, CancellationToken.None);
        var foreign = await read.ServiceProvider.GetRequiredService<ILoanScenarioRepository>().GetAsync("owner-b", scenario.Id, CancellationToken.None);

        Assert.Null(foreign);
        Assert.NotNull(back);
        Assert.Equal(("owner-a", DataSource.Synthetic, "1234567.123456", "0.123456", "annual", "360", "bullet", "simple", "2026-12-31"),
            (back.OwnerId, back.Source, back.PrincipalTry, back.Rate, back.RatePeriod, back.TermMonths, back.Method, back.InterestKind, back.StartDate));
        Assert.Equal(1, await ScalarAsync(connectionString, "SELECT count(*) FROM loan_scenarios WHERE \"Source\" = 'Synthetic' AND \"OwnerId\" = 'owner-a'"));
    }
}
