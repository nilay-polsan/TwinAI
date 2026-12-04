using System.Net;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Twin.Web.IntegrationTests;

/// <summary>Spec 0005: lockout after repeated wrong passwords, secure cookies, server-side session revocation.</summary>
[Collection(PostgresCollection.Name)]
[Trait("Category", "Integration")]
public class SessionSecurityTests(PostgresFixture postgres)
{
    private const string Wrong = "not-the-password";

    private async Task<(TwinFactory Factory, ApiClient Client)> StartAsync()
    {
        var factory = new TwinFactory(await postgres.CreateDatabaseAsync());
        return (factory, new ApiClient(factory.CreateClient()));
    }

    private static async Task WrongAttemptsAsync(ApiClient client, int count, string user = "admin")
    {
        for (var i = 0; i < count; i++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.LoginAsync(user, Wrong)).StatusCode);
        }
    }

    private static async Task<T> WithUsersAsync<T>(TwinFactory factory, Func<UserManager<IdentityUser>, Task<T>> action)
    {
        using var scope = factory.Services.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>());
    }

    // --- AC-8, AC-9, AC-10: server-side revocation ------------------------------------------------------------

    /// <summary>The session cookie of a sign-in, as a copy an attacker could replay (a client that keeps no cookies of its own).</summary>
    private static string SessionCookie(HttpResponseMessage login) =>
        login.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("twin.session=", StringComparison.Ordinal)).Split(';')[0];

    private static async Task<HttpStatusCode> ReplayAsync(TwinFactory factory, string cookie, string url)
    {
        using var http = factory.CreateClient(new() { HandleCookies = false });
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Add("Cookie", cookie);
        return (await http.SendAsync(request)).StatusCode;
    }

    [Fact]
    public async Task After_Sign_Out_The_Old_Session_Cookie_Is_Refused_Everywhere()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;
        var login = await client.LoginAsync();
        var copy = SessionCookie(login);
        Assert.Equal(HttpStatusCode.OK, await ReplayAsync(factory, copy, "/api/auth/me"));

        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsync("/api/auth/logout", null)).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, await ReplayAsync(factory, copy, "/api/auth/me"));
        Assert.Equal(HttpStatusCode.Unauthorized, await ReplayAsync(factory, copy, "/api/scenarios"));
    }

    [Fact]
    public async Task After_A_Password_Change_Earlier_Cookies_Are_Refused_And_A_New_Sign_In_Works()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;
        const string newPassword = "Another-Password-67890";
        var copy = SessionCookie(await client.LoginAsync());
        Assert.Equal(HttpStatusCode.OK, await ReplayAsync(factory, copy, "/api/auth/me"));

        var changed = await WithUsersAsync(factory, async users =>
            await users.ChangePasswordAsync((await users.FindByNameAsync("admin"))!, TwinFactory.AdminPassword, newPassword));
        Assert.True(changed.Succeeded);

        Assert.Equal(HttpStatusCode.Unauthorized, await ReplayAsync(factory, copy, "/api/auth/me"));
        var fresh = await client.LoginAsync("admin", newPassword);
        Assert.Equal(HttpStatusCode.OK, fresh.StatusCode);
        Assert.Equal(HttpStatusCode.OK, await ReplayAsync(factory, SessionCookie(fresh), "/api/auth/me"));
    }

    [Fact]
    public async Task A_Valid_Session_Keeps_Working_Across_Requests()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;
        Assert.Equal(HttpStatusCode.OK, (await client.LoginAsync()).StatusCode);

        for (var i = 0; i < 5; i++)
        {
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/me")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/scenarios")).StatusCode);
        }
    }

    // --- AC-7: Secure cookies ---------------------------------------------------------------------------------

    [Fact]
    public async Task Outside_Development_The_Session_And_Csrf_Cookies_Are_Always_Secure()
    {
        await using var factory = new TwinFactory(await postgres.CreateDatabaseAsync(), environment: "Production");

        var session = factory.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(CookieAuthenticationDefaults.AuthenticationScheme);
        var csrf = factory.Services.GetRequiredService<IOptions<AntiforgeryOptions>>().Value;

        Assert.Equal(CookieSecurePolicy.Always, session.Cookie.SecurePolicy);
        Assert.Equal(CookieSecurePolicy.Always, csrf.Cookie.SecurePolicy);
    }

    [Fact]
    public async Task In_Development_A_Plain_Http_Sign_In_Still_Works_And_Its_Cookies_Are_Not_Secure()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var login = await client.LoginAsync();
        var csrf = await client.GetAsync("/api/csrf");

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var cookies = login.Headers.GetValues("Set-Cookie").Concat(csrf.Headers.TryGetValues("Set-Cookie", out var more) ? more : []).ToArray();
        Assert.Contains(cookies, c => c.StartsWith("twin.session=", StringComparison.Ordinal));
        Assert.DoesNotContain(cookies, c => c.Contains("secure", StringComparison.OrdinalIgnoreCase));
    }

    // --- AC-1 .. AC-6: lockout --------------------------------------------------------------------------------

    [Fact]
    public async Task Lockout_After_Five_Wrong_Passwords_Rejects_Even_The_Right_Password_And_Gives_No_Cookie()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        await WrongAttemptsAsync(client, 5);
        var locked = await client.LoginAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, locked.StatusCode);
        Assert.False(locked.Headers.TryGetValues("Set-Cookie", out var cookies) && cookies.Any(c => c.StartsWith("twin.session", StringComparison.Ordinal)));
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Lockout_Lasts_Fifteen_Minutes_And_Lifts_By_Itself()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;
        await WrongAttemptsAsync(client, 5);

        var end = await WithUsersAsync(factory, async users => await users.GetLockoutEndDateAsync((await users.FindByNameAsync("admin"))!));
        Assert.NotNull(end);
        Assert.InRange(end.Value - DateTimeOffset.UtcNow, TimeSpan.FromMinutes(14), TimeSpan.FromMinutes(15));

        // One minute still to go: still locked. At the end: the right password works again.
        await WithUsersAsync(factory, async users =>
            await users.SetLockoutEndDateAsync((await users.FindByNameAsync("admin"))!, DateTimeOffset.UtcNow.AddMinutes(1)));
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.LoginAsync()).StatusCode);

        await WithUsersAsync(factory, async users =>
            await users.SetLockoutEndDateAsync((await users.FindByNameAsync("admin"))!, DateTimeOffset.UtcNow.AddSeconds(-1)));
        Assert.Equal(HttpStatusCode.OK, (await client.LoginAsync()).StatusCode);
    }

    [Fact]
    public async Task A_Burst_Of_Parallel_Wrong_Passwords_Still_Locks_The_Account()
    {
        var (factory, _) = await StartAsync();
        await using var _ = factory;

        // Fifty guesses at once: the limit is five, however the requests interleave.
        var burst = Enumerable.Range(0, 50)
            .Select(_ => Task.Run(async () => (await new ApiClient(factory.CreateClient()).LoginAsync("admin", Wrong)).StatusCode));
        Assert.All(await Task.WhenAll(burst), status => Assert.Equal(HttpStatusCode.Unauthorized, status));

        var locked = await WithUsersAsync(factory, async users => await users.IsLockedOutAsync((await users.FindByNameAsync("admin"))!));
        Assert.True(locked);
        Assert.Equal(HttpStatusCode.Unauthorized, (await new ApiClient(factory.CreateClient()).LoginAsync()).StatusCode);
    }

    [Fact]
    public async Task A_Successful_Sign_In_Resets_The_Failure_Count()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        await WrongAttemptsAsync(client, 4);
        Assert.Equal(HttpStatusCode.OK, (await client.LoginAsync()).StatusCode);
        await WrongAttemptsAsync(client, 4);

        Assert.Equal(HttpStatusCode.OK, (await client.LoginAsync()).StatusCode);
    }

    [Fact]
    public async Task A_Locked_Account_Answers_Exactly_Like_A_Wrong_Password_And_An_Unknown_User()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;
        var wrongPassword = await client.LoginAsync("admin", Wrong);
        var unknown = await client.LoginAsync("nobody", Wrong);
        await WrongAttemptsAsync(client, 4);
        var locked = await client.LoginAsync("admin", TwinFactory.AdminPassword);

        using var reference = await ApiClient.Json(wrongPassword);
        foreach (var other in new[] { unknown, locked })
        {
            Assert.Equal(wrongPassword.StatusCode, other.StatusCode);
            using var body = await ApiClient.Json(other);
            Assert.Equal(reference.RootElement.GetProperty("title").GetString(), body.RootElement.GetProperty("title").GetString());
            Assert.Equal(reference.RootElement.GetProperty("status").GetInt32(), body.RootElement.GetProperty("status").GetInt32());
        }
    }

    [Fact]
    public async Task Attempts_With_An_Unknown_User_Name_Lock_Nobody_And_Create_No_Account()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        await WrongAttemptsAsync(client, 10, "nobody");

        Assert.Equal(HttpStatusCode.OK, (await client.LoginAsync()).StatusCode);
        Assert.Null(await WithUsersAsync(factory, users => users.FindByNameAsync("nobody")));
    }

    [Fact]
    public async Task A_Lockout_Is_Logged_Without_The_Password_Or_The_Typed_User_Name()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;
        const string typedUser = "distinctive.typed.name";
        const string typedPassword = "Typed-Secret-Password-987";
        var created = await WithUsersAsync(factory, users => users.CreateAsync(new IdentityUser(typedUser), "Another-Password-67890"));
        Assert.True(created.Succeeded);

        for (var i = 0; i < 5; i++)
        {
            await client.LoginAsync(typedUser, typedPassword);
        }

        var lines = factory.Logs.ToArray();
        var lockLines = lines.Where(l => l.StartsWith("Twin.Web.Auth|", StringComparison.Ordinal)).ToArray();
        Assert.Single(lockLines);
        Assert.Contains("locked out", lockLines[0], StringComparison.Ordinal);
        Assert.DoesNotContain(lines, l => l.Contains(typedPassword, StringComparison.Ordinal));
        Assert.DoesNotContain(lines, l => l.Contains(typedUser, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task An_Account_With_Lockout_Switched_Off_Is_Locked_By_The_Policy_Too()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;
        await WithUsersAsync(factory, async users => await users.SetLockoutEnabledAsync((await users.FindByNameAsync("admin"))!, false));

        await WrongAttemptsAsync(client, 5);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.LoginAsync()).StatusCode);
    }

    [Fact]
    public async Task Parallel_Sign_Outs_With_The_Same_Cookie_All_Succeed_And_The_Cookie_Is_Revoked()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;
        var copy = SessionCookie(await client.LoginAsync());

        var outs = Enumerable.Range(0, 10).Select(_ => Task.Run(async () =>
        {
            // A separate browser holding a copy of the session: its own antiforgery cookie, the copied session cookie.
            using var http = factory.CreateClient();
            http.DefaultRequestHeaders.Add("Cookie", copy);
            return (await new ApiClient(http).PostAsync("/api/auth/logout", null)).StatusCode;
        }));

        Assert.All(await Task.WhenAll(outs), status => Assert.Equal(HttpStatusCode.NoContent, status));
        Assert.Equal(HttpStatusCode.Unauthorized, await ReplayAsync(factory, copy, "/api/auth/me"));
    }
}
