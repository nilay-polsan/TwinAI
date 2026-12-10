using System.Data.Common;
using System.Net;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Twin.Infrastructure.Persistence;

namespace Twin.Web.IntegrationTests;

/// <summary>
/// Spec 0017: a user name the database cannot look up (NUL and other control characters, an unpaired surrogate, an empty name) gets
/// the same 401 and does the same work as a made-up name, and never a 500. The work is counted (database commands and password
/// verifications), as in spec 0014; no wall-clock threshold is asserted.
/// </summary>
[Collection(PostgresCollection.Name)]
[Trait("Category", "Integration")]
public class LoginUsernameTests(PostgresFixture postgres)
{
    private const string Typed = "Typed-Secret-Password-987";

    private static readonly char Backslash = (char)92;

    /// <summary>The user names under test, built from character codes so no control character sits in the source text.</summary>
    private static string NameFor(string label) => label switch
    {
        "NUL after a real name" => "admin" + (char)0,
        "NUL alone" => ((char)0).ToString(),
        "NUL inside a real name" => "adm" + (char)0 + "in",
        "U+0001 inside" => "a" + (char)1 + "b",
        "U+001F inside" => "a" + (char)0x1f + "b",
        "U+007F inside" => "a" + (char)0x7f + "b",
        "U+0085 inside" => "a" + (char)0x85 + "b",
        "tab inside" => "ad" + (char)9 + "min",
        _ => throw new ArgumentOutOfRangeException(nameof(label)),
    };

    private static readonly string[] ControlLabels =
        ["NUL after a real name", "NUL alone", "NUL inside a real name", "U+0001 inside", "U+001F inside", "U+007F inside", "U+0085 inside", "tab inside"];

    public static TheoryData<string> ControlNames => new(ControlLabels);

    /// <summary>Counts every database command; can be told to fail every SELECT (a store that cannot look the user up).</summary>
    private sealed class CommandProbe : DbCommandInterceptor
    {
        private int _commands;
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, int> _kinds = new();

        public volatile bool FailSelects;

        public int Commands => Volatile.Read(ref _commands);

        public string Kinds => string.Join("|", _kinds.OrderBy(k => k.Key, StringComparer.Ordinal).Select(k => k.Key + "=" + k.Value));

        public void Reset()
        {
            Interlocked.Exchange(ref _commands, 0);
            _kinds.Clear();
        }

        private void Seen(DbCommand command)
        {
            Interlocked.Increment(ref _commands);
            var kind = command.CommandText.TrimStart().Split(' ', 2)[0].ToUpperInvariant();
            _kinds.AddOrUpdate(kind, 1, (_, n) => n + 1);
            if (FailSelects && kind == "SELECT")
            {
                throw new InvalidOperationException("secret-store-detail Host=db.internal Password=hunter2");
            }
        }

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            Seen(command);
            return ValueTask.FromResult(result);
        }

        public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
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

        public override InterceptionResult<int> NonQueryExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<int> result)
        {
            Seen(command);
            return result;
        }
    }

    /// <summary>The real hasher, counting password verifications.</summary>
    private sealed class VerifyCounter : IPasswordHasher<IdentityUser>
    {
        private readonly PasswordHasher<IdentityUser> _inner = new();
        private int _verifications;

        public int Verifications => Volatile.Read(ref _verifications);

        public void Reset() => Interlocked.Exchange(ref _verifications, 0);

        public string HashPassword(IdentityUser user, string password) => _inner.HashPassword(user, password);

        public PasswordVerificationResult VerifyHashedPassword(IdentityUser user, string hashedPassword, string providedPassword)
        {
            Interlocked.Increment(ref _verifications);
            return _inner.VerifyHashedPassword(user, hashedPassword, providedPassword);
        }
    }

    private sealed record Started(TwinFactory Factory, HttpClient Http, CommandProbe Probe, VerifyCounter Verifies);

    private async Task<Started> StartAsync(string environment = "Development", string adminUser = "admin")
    {
        var probe = new CommandProbe();
        var verifies = new VerifyCounter();
        var factory = new TwinFactory(
            await postgres.CreateDatabaseAsync(),
            adminUser: adminUser,
            environment: environment,
            configureServices: services =>
            {
                services.ConfigureDbContext<TwinDbContext>(o => o.AddInterceptors(probe));
                services.Remove(services.Single(d => d.ServiceType == typeof(IPasswordHasher<IdentityUser>)));
                services.AddSingleton<IPasswordHasher<IdentityUser>>(verifies);
            });
        var http = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            // Outside Development the session and antiforgery cookies are Secure: only an https base address sends them back.
            BaseAddress = new Uri(environment == "Production" ? "https://localhost" : "http://localhost"),
        });
        return new Started(factory, http, probe, verifies);
    }

    private static string JsonString(string value)
    {
        var sb = new StringBuilder();
        foreach (var c in value)
        {
            if (c < 32 || (c >= 0xD800 && c <= 0xDFFF) || c == '"' || c == Backslash)
            {
                sb.Append(Backslash).Append('u').Append(((int)c).ToString("x4"));
            }
            else
            {
                sb.Append(c);
            }
        }

        return sb.ToString();
    }

    private static async Task<string> TokenAsync(HttpClient http)
    {
        using var doc = System.Text.Json.JsonDocument.Parse(await http.GetStringAsync("/api/csrf"));
        return doc.RootElement.GetProperty("token").GetString()!;
    }

    /// <summary>A sign-in with the user name written exactly as given (null: the property is left out), the way a browser or a script could send it.</summary>
    private static async Task<HttpResponseMessage> SignInAsync(HttpClient http, string? username, string password = Typed, string? token = null)
    {
        token ??= await TokenAsync(http);
        var user = username is null ? "" : "\"username\":\"" + JsonString(username) + "\",";
        var json = "{" + user + "\"password\":\"" + JsonString(password) + "\"}";
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login") { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        request.Headers.Add("X-CSRF-TOKEN", token);
        return await http.SendAsync(request);
    }

    /// <summary>The raw JSON body, for a name that cannot be written as a .NET string (an unpaired surrogate escape).</summary>
    private static async Task<HttpResponseMessage> SignInRawAsync(HttpClient http, string rawJson)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login") { Content = new StringContent(rawJson, Encoding.UTF8, "application/json") };
        request.Headers.Add("X-CSRF-TOKEN", await TokenAsync(http));
        return await http.SendAsync(request);
    }

    private static async Task<string> AnswerAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        using var doc = System.Text.Json.JsonDocument.Parse(body);
        var fields = string.Join("|", doc.RootElement.EnumerateObject().Where(p => p.Name != "traceId").OrderBy(p => p.Name).Select(p => p.Name + "=" + p.Value));
        var headers = string.Join("|", response.Headers.Concat(response.Content.Headers)
            .Where(h => h.Key is not ("Date" or "Content-Length"))
            .OrderBy(h => h.Key, StringComparer.Ordinal).Select(h => h.Key + "=" + string.Join(",", h.Value)));
        return (int)response.StatusCode + "#" + fields + "#" + headers + "#cookie=" + response.Headers.Contains("Set-Cookie");
    }

    // AC-1
    [Theory]
    [MemberData(nameof(ControlNames))]
    public async Task A_Name_With_A_Control_Character_Gets_The_Same_401_As_A_Made_Up_Name(string label)
    {
        var s = await StartAsync();
        await using var _ = s.Factory;

        var madeUp = await AnswerAsync(await SignInAsync(s.Http, "nobody"));
        var answer = await AnswerAsync(await SignInAsync(s.Http, NameFor(label)));

        Assert.StartsWith("401#", answer, StringComparison.Ordinal);
        Assert.Equal(madeUp, answer);
        Assert.EndsWith("cookie=False", answer, StringComparison.Ordinal);
    }

    // AC-3
    [Fact]
    public async Task A_Name_The_Database_Cannot_Look_Up_Does_The_Same_Work_As_A_Made_Up_Name()
    {
        var s = await StartAsync();
        await using var _ = s.Factory;
        s.Probe.Reset();
        s.Verifies.Reset();
        Assert.Equal(HttpStatusCode.Unauthorized, (await SignInAsync(s.Http, "nobody")).StatusCode);
        var (commands, kinds) = (s.Probe.Commands, s.Probe.Kinds);
        Assert.True(commands > 0);
        Assert.Equal(1, s.Verifies.Verifications);

        var names = new List<(string Label, string? Name)> { ("missing", null), ("empty", ""), ("spaces only", "   ") };
        foreach (var label in ControlLabels)
        {
            names.Add((label, NameFor(label)));
        }

        foreach (var (label, name) in names)
        {
            s.Probe.Reset();
            s.Verifies.Reset();
            Assert.Equal(HttpStatusCode.Unauthorized, (await SignInAsync(s.Http, name)).StatusCode);

            Assert.True(commands == s.Probe.Commands, $"{label}: {s.Probe.Commands} commands, a made-up name does {commands}");
            Assert.True(kinds == s.Probe.Kinds, $"{label}: {s.Probe.Kinds}, a made-up name does {kinds}");
            Assert.True(s.Verifies.Verifications == 1, $"{label}: {s.Verifies.Verifications} password verifications");
        }
    }

    // AC-3 (unit): an unpaired surrogate never reaches the endpoint through JSON, but the lookup rule still treats it as unlookable.
    [Theory]
    [InlineData("admin", true)]
    [InlineData("  admin  ", true)]
    [InlineData("yönetici-şç", true)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData(null, false)]
    public void The_Lookup_Rule_Accepts_Ordinary_Names_And_Refuses_Empty_Ones(string? name, bool expected) =>
        Assert.Equal(expected, Twin.Web.Api.LoginNames.IsLookable(name));

    [Fact]
    public void The_Lookup_Rule_Refuses_Control_Characters_And_Unpaired_Surrogates_But_Keeps_A_Valid_Pair()
    {
        Assert.False(Twin.Web.Api.LoginNames.IsLookable("a" + (char)0 + "b"));
        Assert.False(Twin.Web.Api.LoginNames.IsLookable("a" + (char)0x1f));
        Assert.False(Twin.Web.Api.LoginNames.IsLookable("a" + (char)0x7f));
        Assert.False(Twin.Web.Api.LoginNames.IsLookable(((char)0xD800).ToString()));
        Assert.False(Twin.Web.Api.LoginNames.IsLookable("a" + (char)0xDC00 + "b"));
        Assert.True(Twin.Web.Api.LoginNames.IsLookable("a" + char.ConvertFromUtf32(0x1F600) + "b"));
        Assert.True(Twin.Web.Api.LoginNames.IsLookable("adm" + (char)0x200B + "in"));
    }

    // AC-4
    [Fact]
    public async Task A_Name_The_Database_Cannot_Look_Up_Causes_No_Database_Error_And_Leaves_Nothing_In_The_Answer_Or_The_Logs()
    {
        var s = await StartAsync();
        await using var _ = s.Factory;
        var typedName = "admin" + (char)0 + "distinctive-name";

        var response = await SignInAsync(s.Http, typedName);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.DoesNotContain("22021", body);
        Assert.DoesNotContain("Npgsql", body);
        Assert.DoesNotContain("distinctive-name", body);
        Assert.DoesNotContain(Typed, body);
        var lines = s.Factory.Logs.ToArray();
        Assert.DoesNotContain(lines, l => l.Contains("22021") || l.Contains("Npgsql", StringComparison.OrdinalIgnoreCase) || l.Contains("PostgresException"));
        Assert.DoesNotContain(lines, l => l.Contains("distinctive-name") || l.Contains(Typed, StringComparison.Ordinal));
        Assert.DoesNotContain(s.Factory.LogExceptions, e => e.Contains("22021") || e.Contains("PostgresException"));
    }

    // AC-5
    [Fact]
    public async Task Ten_Attempts_With_A_Real_Name_And_A_NUL_Neither_Count_Against_Nor_Lock_That_Account()
    {
        var s = await StartAsync();
        await using var _ = s.Factory;

        for (var i = 0; i < 10; i++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await SignInAsync(s.Http, NameFor("NUL after a real name"), "Wrong-Password-12345")).StatusCode);
        }

        var signIn = await SignInAsync(s.Http, "admin", TwinFactory.AdminPassword);
        Assert.Equal(HttpStatusCode.OK, signIn.StatusCode);
    }

    // AC-6 (A-2): Identity allows letters, digits and - . _ @ + in user names, so an account cannot have Turkish letters; a typed name with
    // Turkish letters is an ordinary made-up name (401, never a 500). Names with the allowed punctuation, extra whitespace and other case resolve.
    [Fact]
    public async Task An_Account_Name_With_Punctuation_Signs_In_Whitespace_And_Case_Still_Resolve_And_A_Turkish_Typed_Name_Is_An_Ordinary_Unknown_Name()
    {
        var s = await StartAsync(adminUser: "yonetici.sc-1@polsan");
        await using var _ = s.Factory;

        Assert.Equal(HttpStatusCode.OK, (await SignInAsync(s.Http, "yonetici.sc-1@polsan", TwinFactory.AdminPassword)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SignInAsync(s.Http, "  YONETICI.SC-1@POLSAN ", TwinFactory.AdminPassword)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SignInAsync(s.Http, "yonetici.sc-1@polsan", "Wrong-Password-12345")).StatusCode);

        var madeUp = await AnswerAsync(await SignInAsync(s.Http, "nobody"));
        Assert.Equal(madeUp, await AnswerAsync(await SignInAsync(s.Http, "yönetici-şç")));
    }

    // Review round 1, L-2 (spec R-5, trimming unchanged): the name is trimmed BEFORE the lookup rule, so a leading or trailing character that
    // .NET trims (NBSP, U+0085, tab, newline) is removed and the rest resolves to the real account. Pinned here so it is neither accidental nor lost.
    [Theory]
    [InlineData("trailing U+0085")]
    [InlineData("leading NBSP")]
    [InlineData("tab before, newline after")]
    public async Task A_Leading_Or_Trailing_Character_That_Trimming_Removes_Resolves_To_The_Real_Account(string label)
    {
        var s = await StartAsync();
        await using var _ = s.Factory;

        Assert.Equal(HttpStatusCode.OK, (await SignInAsync(s.Http, TrimmedName(label), TwinFactory.AdminPassword)).StatusCode);
    }

    [Fact]
    public async Task Wrong_Passwords_With_A_Trimmed_Name_Count_Against_The_Real_Account_But_A_NUL_That_Trimming_Leaves_Does_Not()
    {
        var s = await StartAsync();
        await using var _ = s.Factory;

        // A NUL stays after the trim, so the name is unlookable (a made-up name): ten wrong attempts touch no real account.
        for (var i = 0; i < 10; i++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await SignInAsync(s.Http, "  admin" + (char)0 + "  ", "Wrong-Password-12345")).StatusCode);
        }

        Assert.Equal(HttpStatusCode.OK, (await SignInAsync(s.Http, "admin", TwinFactory.AdminPassword)).StatusCode);

        // The same wrong attempts with a name that trims to "admin" count against it: five failures lock the real account, the right password is refused.
        using var other = s.Factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("http://localhost") });
        for (var i = 0; i < 5; i++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await SignInAsync(other, TrimmedName("trailing U+0085"), "Wrong-Password-12345")).StatusCode);
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await SignInAsync(other, "admin", TwinFactory.AdminPassword)).StatusCode);
    }

    private static string TrimmedName(string label) => label switch
    {
        "trailing U+0085" => "admin" + (char)0x85,
        "leading NBSP" => (char)0xA0 + "admin",
        "tab before, newline after" => (char)9 + "admin" + (char)10,
        _ => throw new ArgumentOutOfRangeException(nameof(label)),
    };

    // AC-2 (A-1): an unpaired surrogate in the JSON never reaches the endpoint; the body binder answers 400 whatever the account.
    [Theory]
    [InlineData("high")]
    [InlineData("low-inside")]
    public async Task An_Unpaired_Surrogate_In_The_Json_Name_Gets_A_400_Not_A_500(string which)
    {
        var s = await StartAsync();
        await using var _ = s.Factory;
        var escape = which == "high" ? "ud800" : "udc00";
        var name = which == "high" ? Backslash + escape : "a" + Backslash + escape + "b";

        var response = await SignInRawAsync(s.Http, "{\"username\":\"" + name + "\",\"password\":\"x\"}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    // AC-7
    [Fact]
    public async Task In_Production_A_Name_With_A_NUL_Gets_The_Same_401_And_A_Failing_Store_Gives_A_500_Without_Detail()
    {
        var s = await StartAsync("Production");
        await using var _ = s.Factory;
        var madeUp = await AnswerAsync(await SignInAsync(s.Http, "nobody"));

        foreach (var label in new[] { "NUL after a real name", "NUL alone", "NUL inside a real name", "U+001F inside" })
        {
            Assert.Equal(madeUp, await AnswerAsync(await SignInAsync(s.Http, NameFor(label))));
        }

        var token = await TokenAsync(s.Http);
        s.Probe.FailSelects = true;
        var response = await SignInAsync(s.Http, "nobody", token: token);
        s.Probe.FailSelects = false;
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Contains("\"status\":500", body);
        Assert.DoesNotContain("exception", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("   at ", body);
        Assert.DoesNotContain("secret-store-detail", body);
        Assert.DoesNotContain("hunter2", body);
        Assert.DoesNotContain("SELECT", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Npgsql", body);
        Assert.DoesNotContain("InvalidOperationException", body);
    }
}
