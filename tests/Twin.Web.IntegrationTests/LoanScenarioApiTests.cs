using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace Twin.Web.IntegrationTests;

/// <summary>
/// Spec 0082: saved loan scenarios. A record belongs to the signed-in user; another user's record is indistinguishable from a missing one.
/// Two real Identity users take part wherever ownership matters.
/// </summary>
[Collection(PostgresCollection.Name)]
[Trait("Category", "Integration")]
public class LoanScenarioApiTests(PostgresFixture postgres)
{
    private const string OtherUser = "bob";
    private const string OtherPassword = "Other-Password-12345";

    private static readonly object Valid = new { principalTry = "100000", rate = "0.03", ratePeriod = "monthly", termMonths = "12", method = "annuity" };

    private sealed record Session(TwinFactory Factory, ApiClient Client, string ConnectionString);

    /// <param name="errorDetail">Npgsql then puts the offending key values into a database error text: the strictest setting for the log tests.</param>
    private async Task<Session> StartAsync(bool signedIn = true, bool errorDetail = false)
    {
        var connectionString = await postgres.CreateDatabaseAsync();
        var factory = new TwinFactory(errorDetail ? connectionString + ";Include Error Detail=true" : connectionString);
        var client = new ApiClient(factory.CreateClient());
        if (signedIn)
        {
            Assert.Equal(HttpStatusCode.OK, (await client.LoginAsync()).StatusCode);
        }

        return new Session(factory, client, connectionString);
    }

    /// <summary>A second real account (the application only seeds one), signed in on its own client with its own cookies.</summary>
    private static async Task<(ApiClient Client, string Id)> SecondUserAsync(Session s)
    {
        string id;
        using (var scope = s.Factory.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
            var user = new IdentityUser(OtherUser);
            Assert.True((await users.CreateAsync(user, OtherPassword)).Succeeded);
            id = user.Id;
        }

        var client = new ApiClient(s.Factory.CreateClient());
        Assert.Equal(HttpStatusCode.OK, (await client.LoginAsync(OtherUser, OtherPassword)).StatusCode);
        return (client, id);
    }

    private static Task<HttpResponseMessage> Save(ApiClient client, string? name, object? input = null) =>
        client.PostAsync("/api/loan-scenarios", new { name, input = input ?? Valid });

    private static async Task<string> SaveOkAsync(ApiClient client, string name, object? input = null)
    {
        var response = await Save(client, name, input);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var doc = await ApiClient.Json(response);
        return doc.RootElement.GetProperty("id").GetString()!;
    }

    private static async Task<List<(string Id, string Name)>> ListAsync(ApiClient client)
    {
        var response = await client.GetAsync("/api/loan-scenarios");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var doc = await ApiClient.Json(response);
        return doc.RootElement.EnumerateArray().Select(e => (e.GetProperty("id").GetString()!, e.GetProperty("name").GetString()!)).ToList();
    }

    private static async Task<JsonElement> CodesAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var doc = await ApiClient.Json(response);
        return doc.RootElement.GetProperty("codes").Clone();
    }

    // AC-1
    [Fact]
    public async Task Save_Returns_201_With_The_Saved_Input_And_No_Plan()
    {
        var s = await StartAsync();
        await using var _ = s.Factory;

        var response = await Save(s.Client, "  Konut kredisi  ");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var doc = await ApiClient.Json(response);
        var root = doc.RootElement;
        Assert.Equal(["createdUtc", "id", "input", "name", "source"], root.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal));
        Assert.Equal("Konut kredisi", root.GetProperty("name").GetString());
        Assert.Equal("Synthetic", root.GetProperty("source").GetString());
        Assert.True(DateTime.TryParse(root.GetProperty("createdUtc").GetString(), out var created) && created.Year >= 2026);
        Assert.Equal($"/api/loan-scenarios/{root.GetProperty("id").GetString()}", response.Headers.Location?.OriginalString);
        var input = root.GetProperty("input");
        Assert.Equal(["interestKind", "method", "principalTry", "rate", "ratePeriod", "startDate", "termMonths"], input.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal));
        Assert.Equal("100000", input.GetProperty("principalTry").GetString());
        Assert.Equal("0.03", input.GetProperty("rate").GetString());
        Assert.Equal("monthly", input.GetProperty("ratePeriod").GetString());
        Assert.Equal("12", input.GetProperty("termMonths").GetString());
        Assert.Equal("annuity", input.GetProperty("method").GetString());
        Assert.Equal("compound", input.GetProperty("interestKind").GetString());
        Assert.Equal(JsonValueKind.Null, input.GetProperty("startDate").ValueKind);
    }

    // AC-2
    [Theory]
    [InlineData("rate", "1.5")]
    [InlineData("rate", "0.1234567")]
    [InlineData("principalTry", "0")]
    [InlineData("principalTry", "abc")]
    [InlineData("termMonths", "361")]
    [InlineData("termMonths", "12.5")]
    [InlineData("ratePeriod", "weekly")]
    [InlineData("method", "unknown")]
    [InlineData("interestKind", "weird")]
    [InlineData("startDate", "2026-02-30")]
    [InlineData("startDate", "15.03.2026")]
    public async Task Save_Rejects_Invalid_Input_With_The_Schedule_Codes_And_Stores_Nothing(string field, string value)
    {
        var s = await StartAsync();
        await using var _ = s.Factory;
        var input = new Dictionary<string, string>
        {
            ["principalTry"] = "100000",
            ["rate"] = "0.03",
            ["ratePeriod"] = "monthly",
            ["termMonths"] = "12",
            ["method"] = "annuity",
            [field] = value,
        };
        var schedule = new Dictionary<string, string>(input) { ["side"] = "lender" };

        var saved = await CodesAsync(await Save(s.Client, "Ad", input));

        var computed = await CodesAsync(await s.Client.PostAsync("/api/loan/schedule", schedule));
        Assert.Equal(computed.GetRawText(), saved.GetRawText());
        Assert.Empty(await ListAsync(s.Client));
    }

    // AC-2
    [Fact]
    public async Task Save_Without_Input_Or_Name_Reports_Required_Fields()
    {
        var s = await StartAsync();
        await using var _ = s.Factory;

        var codes = await CodesAsync(await s.Client.PostAsync("/api/loan-scenarios", new { }));

        Assert.Equal("nameRequired", codes.GetProperty("name")[0].GetString());
        Assert.Equal("required", codes.GetProperty("principal")[0].GetString());
        Assert.Empty(await ListAsync(s.Client));
    }

    // AC-3
    [Theory]
    [InlineData(null, "nameRequired")]
    [InlineData("", "nameRequired")]
    [InlineData("   ", "nameRequired")]
    [InlineData("a\u0000b", "nameInvalidCharacters")]
    [InlineData("a\tb", "nameInvalidCharacters")]
    [InlineData("a​b", "nameInvisibleCharacters")]
    [InlineData("a‮b", "nameInvisibleCharacters")]
    public async Task Save_Rejects_A_Bad_Name_And_Stores_Nothing(string? name, string code)
    {
        var s = await StartAsync();
        await using var _ = s.Factory;

        var codes = await CodesAsync(await Save(s.Client, name));

        Assert.Equal(code, codes.GetProperty("name")[0].GetString());
        Assert.Empty(await ListAsync(s.Client));
    }

    // AC-3
    [Fact]
    public async Task Save_Name_Of_100_Characters_Passes_And_101_Is_Refused()
    {
        var s = await StartAsync();
        await using var _ = s.Factory;

        await SaveOkAsync(s.Client, new string('a', 100));
        var codes = await CodesAsync(await Save(s.Client, new string('b', 101)));

        Assert.Equal("nameTooLong", codes.GetProperty("name")[0].GetString());
        Assert.Single(await ListAsync(s.Client));
    }

    // AC-4
    [Fact]
    public async Task Same_Name_Is_Taken_For_The_Same_User_And_Free_For_Another_And_Never_Overwrites()
    {
        var s = await StartAsync();
        await using var _ = s.Factory;
        var bob = (await SecondUserAsync(s)).Client;
        var firstId = await SaveOkAsync(s.Client, "Konut");

        var codes = await CodesAsync(await Save(s.Client, " Konut ", new { principalTry = "5", rate = "0.01", ratePeriod = "annual", termMonths = "3", method = "bullet" }));
        var bobId = await SaveOkAsync(bob, "Konut");

        Assert.Equal("nameTaken", codes.GetProperty("name")[0].GetString());
        Assert.NotEqual(firstId, bobId);
        using var kept = await ApiClient.Json(await s.Client.GetAsync($"/api/loan-scenarios/{firstId}"));
        Assert.Equal("100000", kept.RootElement.GetProperty("input").GetProperty("principalTry").GetString());
        Assert.Single(await ListAsync(s.Client));
    }

    // AC-5
    [Fact]
    public async Task List_Shows_Only_The_Callers_Records_Newest_First_With_Id_Name_And_Time_Only()
    {
        var s = await StartAsync();
        await using var _ = s.Factory;
        var bob = (await SecondUserAsync(s)).Client;
        var first = await SaveOkAsync(s.Client, "Birinci");
        await SaveOkAsync(bob, "Bob'un");
        var second = await SaveOkAsync(s.Client, "İkinci");
        var third = await SaveOkAsync(s.Client, "Üçüncü");

        var mine = await ListAsync(s.Client);
        var his = await ListAsync(bob);

        Assert.Equal([(third, "Üçüncü"), (second, "İkinci"), (first, "Birinci")], mine);
        Assert.Equal(["Bob'un"], his.Select(x => x.Name));
        using var raw = await ApiClient.Json(await s.Client.GetAsync("/api/loan-scenarios"));
        Assert.Equal(["createdUtc", "id", "name"], raw.RootElement[0].EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal));
    }

    // AC-6
    [Fact]
    public async Task Open_Returns_The_Saved_Values_Exactly_And_After_A_New_Host()
    {
        var s = await StartAsync();
        var input = new { principalTry = "1000.50", rate = "0.123456", ratePeriod = "annual", termMonths = "24", method = "equalPrincipal", interestKind = "simple", startDate = "2026-03-15" };
        string id;
        await using (s.Factory)
        {
            id = await SaveOkAsync(s.Client, "Hassas", input);
            var withZeros = await SaveOkAsync(s.Client, "Sıfırlı", new { principalTry = "250000.00", rate = "0.0300", ratePeriod = "monthly", termMonths = "12", method = "annuity" });
            using var zeros = await ApiClient.Json(await s.Client.GetAsync($"/api/loan-scenarios/{withZeros}"));
            Assert.Equal("250000", zeros.RootElement.GetProperty("input").GetProperty("principalTry").GetString());
            Assert.Equal("0.03", zeros.RootElement.GetProperty("input").GetProperty("rate").GetString());
        }

        // A fresh host and a fresh connection over the same database: what was stored is what comes back.
        await using var again = new TwinFactory(s.ConnectionString);
        var client = new ApiClient(again.CreateClient());
        Assert.Equal(HttpStatusCode.OK, (await client.LoginAsync()).StatusCode);
        var opened = await client.GetAsync($"/api/loan-scenarios/{id}");

        Assert.Equal(HttpStatusCode.OK, opened.StatusCode);
        using var doc = await ApiClient.Json(opened);
        Assert.Equal("Hassas", doc.RootElement.GetProperty("name").GetString());
        Assert.Equal("Synthetic", doc.RootElement.GetProperty("source").GetString());
        var back = doc.RootElement.GetProperty("input");
        Assert.Equal("1000.5", back.GetProperty("principalTry").GetString());
        Assert.Equal("0.123456", back.GetProperty("rate").GetString());
        Assert.Equal("annual", back.GetProperty("ratePeriod").GetString());
        Assert.Equal("24", back.GetProperty("termMonths").GetString());
        Assert.Equal("equalPrincipal", back.GetProperty("method").GetString());
        Assert.Equal("simple", back.GetProperty("interestKind").GetString());
        Assert.Equal("2026-03-15", back.GetProperty("startDate").GetString());
        Assert.Equal(input.rate, back.GetProperty("rate").GetString());
    }

    // AC-7
    [Fact]
    public async Task Another_Users_Record_Is_A_404_Like_A_Missing_One_For_Open_And_Delete_And_Stays_Unchanged()
    {
        var s = await StartAsync();
        await using var _ = s.Factory;
        var bob = (await SecondUserAsync(s)).Client;
        var id = await SaveOkAsync(s.Client, "Alice'in");
        var missing = Guid.NewGuid();

        var openOther = await bob.GetAsync($"/api/loan-scenarios/{id}");
        var openMissing = await bob.GetAsync($"/api/loan-scenarios/{missing}");
        var deleteOther = await bob.DeleteAsync($"/api/loan-scenarios/{id}");
        var deleteMissing = await bob.DeleteAsync($"/api/loan-scenarios/{missing}");

        Assert.Equal(HttpStatusCode.NotFound, openOther.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, deleteOther.StatusCode);
        Assert.Equal(await TitleAsync(openMissing), await TitleAsync(openOther));
        Assert.Equal(await TitleAsync(deleteMissing), await TitleAsync(deleteOther));
        Assert.Equal(HttpStatusCode.NotFound, deleteMissing.StatusCode);
        Assert.Equal([(id, "Alice'in")], await ListAsync(s.Client));
        Assert.Equal(HttpStatusCode.OK, (await s.Client.GetAsync($"/api/loan-scenarios/{id}")).StatusCode);
        Assert.Empty(await ListAsync(bob));
    }

    private static async Task<string?> TitleAsync(HttpResponseMessage response)
    {
        using var doc = await ApiClient.Json(response);
        return doc.RootElement.GetProperty("title").GetString();
    }

    // AC-7: the owner is the session's, never something the body says.
    [Fact]
    public async Task Save_Ignores_An_Owner_Sent_In_The_Body()
    {
        var s = await StartAsync();
        await using var _ = s.Factory;
        var (bob, bobId) = await SecondUserAsync(s);

        var response = await s.Client.PostAsync("/api/loan-scenarios", new { name = "Sahte sahip", input = Valid, ownerId = bobId });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Empty(await ListAsync(bob));
        Assert.Single(await ListAsync(s.Client));
    }

    // AC-8
    [Fact]
    public async Task Delete_Removes_The_Own_Record_And_The_Name_Can_Be_Used_Again()
    {
        var s = await StartAsync();
        await using var _ = s.Factory;
        var id = await SaveOkAsync(s.Client, "Silinecek");

        var deleted = await s.Client.DeleteAsync($"/api/loan-scenarios/{id}");

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await s.Client.GetAsync($"/api/loan-scenarios/{id}")).StatusCode);
        Assert.Empty(await ListAsync(s.Client));
        Assert.Equal(HttpStatusCode.NotFound, (await s.Client.DeleteAsync($"/api/loan-scenarios/{id}")).StatusCode);
        await SaveOkAsync(s.Client, "Silinecek");
        Assert.Single(await ListAsync(s.Client));
    }

    // AC-8: a malformed id is a plain 404, never a 500.
    [Fact]
    public async Task A_Malformed_Id_Is_A_404_Not_A_500()
    {
        var s = await StartAsync();
        await using var _ = s.Factory;

        Assert.Equal(HttpStatusCode.NotFound, (await s.Client.GetAsync("/api/loan-scenarios/not-a-guid")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await s.Client.DeleteAsync("/api/loan-scenarios/not-a-guid")).StatusCode);
    }

    // AC-9
    [Fact]
    public async Task The_51st_Record_Of_A_User_Is_Refused_Another_User_Is_Not_Affected_And_Deleting_Frees_A_Slot()
    {
        var s = await StartAsync();
        await using var _ = s.Factory;
        var bob = (await SecondUserAsync(s)).Client;
        string last = "";
        for (var i = 1; i <= 50; i++)
        {
            last = await SaveOkAsync(s.Client, $"Kayıt {i}");
        }

        var refused = await CodesAsync(await Save(s.Client, "Kayıt 51"));
        await SaveOkAsync(bob, "Bob'un ilki");

        Assert.Equal("loanScenarioLimit", refused.GetProperty("name")[0].GetString());
        Assert.Equal(50, (await ListAsync(s.Client)).Count);
        Assert.Equal(HttpStatusCode.NoContent, (await s.Client.DeleteAsync($"/api/loan-scenarios/{last}")).StatusCode);
        await SaveOkAsync(s.Client, "Kayıt 51");
        Assert.Equal(50, (await ListAsync(s.Client)).Count);
    }

    // AC-10
    [Fact]
    public async Task Every_Endpoint_Needs_A_Session()
    {
        var s = await StartAsync(signedIn: false);
        await using var _ = s.Factory;
        var id = Guid.NewGuid();

        Assert.Equal(HttpStatusCode.Unauthorized, (await s.Client.GetAsync("/api/loan-scenarios")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await s.Client.GetAsync($"/api/loan-scenarios/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Save(s.Client, "Anonim")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await s.Client.DeleteAsync($"/api/loan-scenarios/{id}")).StatusCode);
    }

    // AC-10
    [Fact]
    public async Task Save_And_Delete_Need_A_Valid_Csrf_Token()
    {
        var s = await StartAsync();
        await using var _ = s.Factory;
        var id = await SaveOkAsync(s.Client, "Korunan");

        var save = await s.Client.PostAsync("/api/loan-scenarios", new { name = "Tokensız", input = Valid }, withCsrf: false);
        var delete = await s.Client.DeleteAsync($"/api/loan-scenarios/{id}", withCsrf: false);

        Assert.Equal(HttpStatusCode.BadRequest, save.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, delete.StatusCode);
        Assert.Equal([(id, "Korunan")], await ListAsync(s.Client));
    }

    // AC-10
    [Fact]
    public async Task No_Log_Line_Carries_The_Name_The_Values_Or_The_Owner()
    {
        var s = await StartAsync();
        await using var _ = s.Factory;
        var (bob, bobId) = await SecondUserAsync(s);
        var input = new { principalTry = "123456.789", rate = "0.0417", ratePeriod = "monthly", termMonths = "37", method = "annuity", startDate = "2031-07-19" };

        var id = await SaveOkAsync(s.Client, "GizliAd-Xyz-Kredisi", input);
        await Save(s.Client, "GizliAd-Xyz-Kredisi", input);
        await Save(s.Client, "Hatalı-Gizli-Ad", new { principalTry = "123456.789", rate = "9" });
        await s.Client.GetAsync($"/api/loan-scenarios/{id}");
        await bob.GetAsync($"/api/loan-scenarios/{id}");
        await bob.DeleteAsync($"/api/loan-scenarios/{id}");
        await s.Client.DeleteAsync($"/api/loan-scenarios/{id}");

        var lines = s.Factory.Logs.ToArray();
        string[] secrets = ["GizliAd-Xyz-Kredisi", "Hatalı-Gizli-Ad", "123456.789", "0.0417", "2031-07-19", bobId];
        foreach (var secret in secrets)
        {
            Assert.DoesNotContain(lines, l => l.Contains(secret, StringComparison.OrdinalIgnoreCase));
        }
    }

    // AC-10, review M-1: the duplicate-name path must not run into the unique index: its error (and the framework's log of it) carries "Key (OwnerId, Name)=(...)".
    [Fact]
    public async Task A_Duplicate_Name_Leaves_Neither_The_Name_Nor_The_Owner_In_Any_Log_Line_Or_Exception_Text()
    {
        var s = await StartAsync(errorDetail: true);
        await using var _ = s.Factory;
        string ownerId;
        using (var scope = s.Factory.Services.CreateScope())
        {
            ownerId = (await scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>().FindByNameAsync("admin"))!.Id;
        }

        await SaveOkAsync(s.Client, "Yinelenen-Gizli-Ad");
        var linesBefore = s.Factory.Logs.Count;
        var again = await Save(s.Client, "Yinelenen-Gizli-Ad");

        Assert.Equal(HttpStatusCode.BadRequest, again.StatusCode);
        string[] secrets = ["Yinelenen-Gizli-Ad", ownerId];
        var everything = s.Factory.Logs.Concat(s.Factory.LogExceptions).ToArray();
        foreach (var secret in secrets)
        {
            Assert.DoesNotContain(everything, l => l.Contains(secret, StringComparison.OrdinalIgnoreCase));
        }

        // The unique index is only the fallback: the ordinary duplicate never reaches it, so the framework logs no database error for the duplicate request.
        Assert.DoesNotContain(s.Factory.Logs.Skip(linesBefore), l => l.Contains("|Error|", StringComparison.Ordinal) && l.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal));
    }
}
