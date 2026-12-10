using System.Data.Common;
using System.Net;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Twin.Infrastructure.Persistence;

namespace Twin.Web.IntegrationTests;

/// <summary>
/// Spec 0014: a failed sign-in does the same work whether the user name exists, the password is wrong or the account is locked,
/// so the response time does not tell a real user name from a made-up one. The proof is "the same work", counted: the database
/// commands issued before the response and the password verifications. No wall-clock threshold is asserted.
/// </summary>
[Collection(PostgresCollection.Name)]
[Trait("Category", "Integration")]
public class LoginTimingTests(PostgresFixture postgres)
{
    private const string Wrong = "not-the-password";

    /// <summary>
    /// A store that cannot save, failing BEFORE any command so that the exception is not wrapped by the framework: the secret sits in
    /// the exception's own (outer) message, which is the one an application's catch block could log by mistake (VERIFY round 1, 10d/10f).
    /// </summary>
    private sealed class SaveFailer : SaveChangesInterceptor
    {
        public const string Secret = "secret-store-detail Host=db.internal Password=hunter2";

        public volatile bool Fail;

        public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result) =>
            Fail ? throw new InvalidOperationException(Secret) : result;

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default) =>
            Fail ? throw new InvalidOperationException(Secret) : ValueTask.FromResult(result);
    }

    /// <summary>Counts every database command; can be told to fail every UPDATE (a store that cannot save the failed attempt).</summary>
    private sealed class CommandProbe : DbCommandInterceptor
    {
        /// <summary>The save-level failure (outer message holds the secret); registered next to this probe.</summary>
        public readonly SaveFailer Saves = new();

        private int _commands;
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, int> _kinds = new();

        public int Commands => Volatile.Read(ref _commands);

        /// <summary>The commands by kind (SELECT, UPDATE, INSERT, ...), for example "SELECT=3|UPDATE=1".</summary>
        public string Kinds => string.Join("|", _kinds.OrderBy(k => k.Key, StringComparer.Ordinal).Select(k => k.Key + "=" + k.Value));

        public volatile bool FailUpdates;

        public void Reset()
        {
            Interlocked.Exchange(ref _commands, 0);
            _kinds.Clear();
        }

        private void Seen(DbCommand command)
        {
            Interlocked.Increment(ref _commands);
            _kinds.AddOrUpdate(command.CommandText.TrimStart().Split(' ', 2)[0].ToUpperInvariant(), 1, (_, n) => n + 1);
            if (FailUpdates && command.CommandText.TrimStart().StartsWith("UPDATE", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("secret-store-detail Host=db.internal Password=hunter2");
            }
        }

        public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
        {
            Seen(command);
            return result;
        }

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            Seen(command);
            return ValueTask.FromResult(result);
        }

        public override InterceptionResult<int> NonQueryExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<int> result)
        {
            Seen(command);
            return result;
        }

        public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            Seen(command);
            return ValueTask.FromResult(result);
        }

        public override InterceptionResult<object> ScalarExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<object> result)
        {
            Seen(command);
            return result;
        }

        public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<object> result, CancellationToken cancellationToken = default)
        {
            Seen(command);
            return ValueTask.FromResult(result);
        }
    }

    /// <summary>The real hasher, counting how many times a password is verified.</summary>
    private sealed class VerifyCounter : IPasswordHasher<IdentityUser>
    {
        private readonly PasswordHasher<IdentityUser> _inner = new();
        private int _verifications;
        private int _hashes;

        public int Verifications => Volatile.Read(ref _verifications);

        /// <summary>How many times a new password hash was made (the costly step the dummy check must not repeat per request).</summary>
        public int Hashes => Volatile.Read(ref _hashes);

        public void Reset()
        {
            Interlocked.Exchange(ref _verifications, 0);
            Interlocked.Exchange(ref _hashes, 0);
        }

        public string HashPassword(IdentityUser user, string password)
        {
            Interlocked.Increment(ref _hashes);
            return _inner.HashPassword(user, password);
        }

        public PasswordVerificationResult VerifyHashedPassword(IdentityUser user, string hashedPassword, string providedPassword)
        {
            Interlocked.Increment(ref _verifications);
            return _inner.VerifyHashedPassword(user, hashedPassword, providedPassword);
        }
    }

    private async Task<(TwinFactory Factory, ApiClient Client, CommandProbe Probe, VerifyCounter Verifies)> StartAsync()
    {
        var probe = new CommandProbe();
        var verifies = new VerifyCounter();
        var factory = new TwinFactory(
            await postgres.CreateDatabaseAsync(),
            configureServices: services =>
            {
                services.ConfigureDbContext<TwinDbContext>(o => o.AddInterceptors(probe, probe.Saves));
                services.Remove(services.Single(d => d.ServiceType == typeof(IPasswordHasher<IdentityUser>)));
                services.AddSingleton<IPasswordHasher<IdentityUser>>(verifies);
            });
        return (factory, new ApiClient(factory.CreateClient()), probe, verifies);
    }

    private static async Task LockAdminAsync(ApiClient client)
    {
        for (var i = 0; i < 5; i++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.LoginAsync("admin", Wrong)).StatusCode);
        }
    }

    /// <summary>The three failed sign-ins, one after the other on a fresh application: the made-up name, the wrong password, the locked account.</summary>
    private static async IAsyncEnumerable<(string State, string User, string Password)> FailedSignInsAsync(ApiClient client)
    {
        yield return ("unknown", "nobody", Wrong);
        yield return ("wrong password", "admin", Wrong);
        await LockAdminAsync(client);
        yield return ("locked", "admin", Wrong);
    }

    // AC-2
    [Fact]
    public async Task A_Failed_Sign_In_Issues_The_Same_Number_Of_Database_Commands_Whatever_The_Reason()
    {
        var (factory, client, probe, _) = await StartAsync();
        await using var _ = factory;
        var counts = new Dictionary<string, int>();
        var kinds = new Dictionary<string, string>();

        await foreach (var (state, user, password) in FailedSignInsAsync(client))
        {
            probe.Reset();
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.LoginAsync(user, password)).StatusCode);
            counts[state] = probe.Commands;
            kinds[state] = probe.Kinds;
        }

        Assert.All(counts.Values, count => Assert.True(count > 0));
        Assert.Single(counts.Values.Distinct());
        // Review L-2: not only the same total, the same kinds of command (a read swapped for a write would show here).
        Assert.Single(kinds.Values.Distinct());
        Assert.Contains("UPDATE=", kinds["unknown"]);
        Assert.Contains("SELECT=", kinds["unknown"]);
    }

    // Review L-2: the dummy password hash is made once at start-up, so the first unknown-name sign-in costs what every later one does.
    [Fact]
    public async Task The_First_Unknown_Name_Sign_In_Does_Not_Make_A_New_Password_Hash()
    {
        var (factory, client, _, verifies) = await StartAsync();
        await using var _ = factory;
        verifies.Reset();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.LoginAsync("nobody", Wrong)).StatusCode);

        Assert.Equal(0, verifies.Hashes);
        Assert.Equal(1, verifies.Verifications);
    }

    // AC-3
    [Fact]
    public async Task A_Failed_Sign_In_Verifies_A_Password_Exactly_Once_Whatever_The_Reason()
    {
        var (factory, client, _, verifies) = await StartAsync();
        await using var _ = factory;
        var counts = new Dictionary<string, int>();

        await foreach (var (state, user, password) in FailedSignInsAsync(client))
        {
            verifies.Reset();
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.LoginAsync(user, password)).StatusCode);
            counts[state] = verifies.Verifications;
        }

        Assert.All(counts.Values, count => Assert.Equal(1, count));
    }

    // AC-1
    [Fact]
    public async Task The_Three_Failed_Sign_Ins_Answer_With_The_Same_Status_Body_And_Headers_And_No_Session_Cookie()
    {
        var (factory, client, _, _) = await StartAsync();
        await using var _ = factory;
        var answers = new List<(string State, HttpStatusCode Status, string Body, string Headers)>();

        await foreach (var (state, user, password) in FailedSignInsAsync(client))
        {
            var response = await client.LoginAsync(user, password);
            Assert.False(response.Headers.Contains("Set-Cookie"));
            using var doc = await ApiClient.Json(response);
            var body = string.Join("|", doc.RootElement.EnumerateObject().Where(p => p.Name != "traceId").OrderBy(p => p.Name).Select(p => p.Name + "=" + p.Value));
            var headers = string.Join("|", response.Headers.Concat(response.Content.Headers)
                .Where(h => h.Key is not ("Date" or "Content-Length"))
                .OrderBy(h => h.Key, StringComparer.Ordinal).Select(h => h.Key + "=" + string.Join(",", h.Value)));
            answers.Add((state, response.StatusCode, body, headers));
        }

        Assert.Equal(3, answers.Count);
        Assert.All(answers, a => Assert.Equal(HttpStatusCode.Unauthorized, a.Status));
        Assert.Single(answers.Select(a => a.Body).Distinct());
        Assert.Single(answers.Select(a => a.Headers).Distinct());
    }

    // AC-7
    // "command": the store fails inside a command (the framework wraps it, the secret is in the inner exception);
    // "save": the store fails before any command (the secret is in the exception's own message: logging ex.Message would leak it).
    [Theory]
    [InlineData("unknown", "command")]
    [InlineData("wrong password", "command")]
    [InlineData("locked", "command")]
    [InlineData("unknown", "save")]
    [InlineData("wrong password", "save")]
    [InlineData("locked", "save")]
    public async Task A_Store_That_Cannot_Save_The_Failed_Attempt_Still_Gets_The_Same_401_And_Leaks_Nothing(string state, string where)
    {
        var (factory, client, probe, _) = await StartAsync();
        await using var _ = factory;
        const string typedUser = "distinctive.typed.name";
        const string typedPassword = "Typed-Secret-Password-987";
        var user = state == "unknown" ? typedUser : "admin";
        if (state == "locked")
        {
            await LockAdminAsync(client);
        }

        FailTheStore(probe, where, true);
        var response = await client.LoginAsync(user, typedPassword);
        FailTheStore(probe, where, false);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains("Kullanıcı adı veya parola hatalı.", body);
        Assert.DoesNotContain("secret-store-detail", body);
        Assert.DoesNotContain("hunter2", body);
        Assert.DoesNotContain("InvalidOperationException", body);
        Assert.DoesNotContain("   at ", body);
        var lines = factory.Logs.ToArray();
        // The application's own lines carry no store detail; the framework's own database log (parameters masked) is not ours to edit.
        Assert.DoesNotContain(lines.Where(l => l.StartsWith("Twin.", StringComparison.Ordinal)), l => l.Contains("secret-store-detail") || l.Contains("hunter2"));
        Assert.DoesNotContain(lines, l => l.Contains(typedPassword, StringComparison.Ordinal));
        Assert.DoesNotContain(lines, l => l.Contains(typedUser, StringComparison.OrdinalIgnoreCase));
        // Review L-1: an exception handed to the logger would not show in the rendered line, so look at the exceptions themselves:
        // the application's own entries carry none, and no entry's exception text holds the typed password or name.
        var exceptions = factory.LogExceptions.ToArray();
        Assert.DoesNotContain(exceptions, e => e.StartsWith("Twin.", StringComparison.Ordinal));
        Assert.DoesNotContain(exceptions, e => e.Contains(typedPassword, StringComparison.Ordinal) || e.Contains(typedUser, StringComparison.OrdinalIgnoreCase));
        // VERIFY 10d/10f: the store's own message (here the exception's outer message) reaches no application log line, even rendered.
        Assert.DoesNotContain(lines.Where(l => l.StartsWith("Twin.", StringComparison.Ordinal)), l => l.Contains("db.internal") || l.Contains("Host="));
    }

    private static void FailTheStore(CommandProbe probe, string where, bool on)
    {
        if (where == "save")
        {
            probe.Saves.Fail = on;
        }
        else
        {
            probe.FailUpdates = on;
        }
    }

    // Review L-3: an account created before the lockout policy (lockout switched off) gets the same 401 as an unknown name when the store cannot save.
    [Theory]
    [InlineData("command")]
    [InlineData("save")]
    public async Task A_Legacy_Account_Whose_Store_Cannot_Save_The_First_Attempt_Still_Gets_The_Same_401(string where)
    {
        var (factory, client, probe, _) = await StartAsync();
        await using var _ = factory;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
            var admin = (await users.FindByNameAsync("admin"))!;
            Assert.True((await users.SetLockoutEnabledAsync(admin, false)).Succeeded);
        }

        FailTheStore(probe, where, true);
        var response = await client.LoginAsync("admin", Wrong);
        FailTheStore(probe, where, false);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains("Kullanıcı adı veya parola hatalı.", body);
        Assert.DoesNotContain("secret-store-detail", body);
        Assert.DoesNotContain(factory.LogExceptions, e => e.StartsWith("Twin.", StringComparison.Ordinal));
        Assert.DoesNotContain(factory.Logs.Where(l => l.StartsWith("Twin.", StringComparison.Ordinal)), l => l.Contains("db.internal") || l.Contains("hunter2"));
    }
}
