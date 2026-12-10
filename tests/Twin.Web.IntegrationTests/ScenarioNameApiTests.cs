using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Npgsql;

namespace Twin.Web.IntegrationTests;

/// <summary>Spec 0019: the save endpoint refuses a scenario name with a control character or an unpaired surrogate, never a 500, never stores it.</summary>
[Collection(PostgresCollection.Name)]
[Trait("Category", "Integration")]
public class ScenarioNameApiTests(PostgresFixture postgres)
{
    private static readonly object Reference = new { initialFundTry = "100000000", memberCount = "50000", monthlyDuesTry = "200", duesIncreaseRate = "0.20" };

    private sealed record Session(TwinFactory Factory, HttpClient Http, ApiClient Client, string ConnectionString);

    private async Task<Session> StartAsync(bool signedIn = true)
    {
        var connectionString = await postgres.CreateDatabaseAsync();
        var factory = new TwinFactory(connectionString);
        var http = factory.CreateClient();
        var client = new ApiClient(http);
        if (signedIn)
        {
            Assert.Equal(HttpStatusCode.OK, (await client.LoginAsync()).StatusCode);
        }

        return new Session(factory, http, client, connectionString);
    }

    private static Task<HttpResponseMessage> Save(Session s, string name) => s.Client.PostAsync("/api/scenarios", new { name, input = Reference });

    private static async Task<int> ListCountAsync(Session s)
    {
        using var list = await ApiClient.Json(await s.Client.GetAsync("/api/scenarios"));
        return list.RootElement.GetArrayLength();
    }

    private static async Task<string?> NameCodeAsync(HttpResponseMessage response)
    {
        using var doc = await ApiClient.Json(response);
        return doc.RootElement.GetProperty("codes").GetProperty("name")[0].GetString();
    }

    // AC-1
    [Theory]
    [InlineData("a\u0000b")]
    [InlineData("a\u0001b")]
    [InlineData("a\u001fb")]
    [InlineData("a\u007fb")]
    [InlineData("a\u0085b")]
    [InlineData("a\tb")]
    [InlineData("a\nb")]
    public async Task Save_Rejects_A_Control_Character_Name_With_A_400(string name)
    {
        var s = await StartAsync();
        await using var _ = s.Factory;

        var response = await Save(s, name);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("nameInvalidCharacters", await NameCodeAsync(response));
    }

    // AC-2
    [Fact]
    public async Task A_Rejected_Name_Stores_Nothing_And_Raises_No_Database_Error()
    {
        var s = await StartAsync();
        await using var _ = s.Factory;
        Assert.Equal(HttpStatusCode.Created, (await Save(s, "Var olan")).StatusCode);

        foreach (var name in new[] { "a\u0000b", "\u0000", "a\u0001b", "a\nb" })
        {
            Assert.Equal(HttpStatusCode.BadRequest, (await Save(s, name)).StatusCode);
        }

        Assert.Equal(1, await ListCountAsync(s));
        var everything = string.Join("\n", s.Factory.Logs.Concat(s.Factory.LogExceptions));
        Assert.DoesNotContain("22021", everything);
        Assert.DoesNotContain("PostgresException", everything);
        Assert.DoesNotContain("Npgsql", everything);
    }

    // AC-3: an unpaired surrogate can only be sent as a raw JSON escape.
    [Theory]
    [InlineData("a\\ud800b")]
    [InlineData("a\\udc00b")]
    public async Task An_Unpaired_Surrogate_In_The_Json_Name_Stores_Nothing_And_Is_Not_A_500(string escapedName)
    {
        var s = await StartAsync();
        await using var _ = s.Factory;
        using var csrf = await ApiClient.Json(await s.Http.GetAsync("/api/csrf"));
        var json = "{\"name\":\"" + escapedName + "\",\"input\":{\"initialFundTry\":\"100000000\",\"memberCount\":\"50000\",\"monthlyDuesTry\":\"200\",\"duesIncreaseRate\":\"0.20\"}}";
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/scenarios") { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        request.Headers.Add("X-CSRF-TOKEN", csrf.RootElement.GetProperty("token").GetString());

        var response = await s.Http.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var body = await ApiClient.Json(response);
        Assert.False(body.RootElement.TryGetProperty("codes", out var codes) && codes.TryGetProperty("name", out var nameCodes), "the binder answers before the name rule: no name code");
        Assert.Equal(0, await ListCountAsync(s));
    }

    // AC-5
    [Fact]
    public async Task Turkish_Punctuation_And_Emoji_Names_Save_And_Reopen_Unchanged()
    {
        var s = await StartAsync();
        await using var _ = s.Factory;

        foreach (var name in new[] { "Şükrü’nün Ağır Senaryosu", "Yıl-1 (zam %20): a/b", "Plan 🙂", new string('a', 100) })
        {
            var saved = await Save(s, name);
            Assert.Equal(HttpStatusCode.Created, saved.StatusCode);
            using var created = await ApiClient.Json(saved);
            using var opened = await ApiClient.Json(await s.Client.GetAsync($"/api/scenarios/{created.RootElement.GetProperty("id").GetString()}"));
            Assert.Equal(name, opened.RootElement.GetProperty("name").GetString());
        }

        Assert.Equal("nameTooLong", await NameCodeAsync(await Save(s, new string('c', 101))));
        Assert.Equal("nameRequired", await NameCodeAsync(await Save(s, "   ")));
        Assert.Equal("nameTaken", await NameCodeAsync(await Save(s, "Plan 🙂")));
    }

    // AC-7
    [Fact]
    public async Task The_Name_Error_Has_The_Turkish_Message_And_The_Existing_Messages_Are_Unchanged()
    {
        var s = await StartAsync();
        await using var _ = s.Factory;

        async Task<string> MessageAsync(string name)
        {
            using var doc = await ApiClient.Json(await Save(s, name));
            return doc.RootElement.GetProperty("errors").GetProperty("name")[0].GetString()!;
        }

        Assert.Equal("Senaryo adı denetim karakteri içeremez.", await MessageAsync("a\u0000b"));
        Assert.Equal("Senaryo adı boş olamaz.", await MessageAsync("  "));
        Assert.Equal("Senaryo adı en çok 100 karakter olabilir.", await MessageAsync(new string('a', 101)));
    }

    // AC-8
    [Fact]
    public async Task A_Stored_Name_With_A_Control_Character_Still_Lists_And_Opens_And_A_Session_Is_Still_Required()
    {
        var s = await StartAsync();
        await using var _ = s.Factory;
        using var saved = await ApiClient.Json(await Save(s, "Eski ad"));
        var id = saved.RootElement.GetProperty("id").GetString()!;
        await using (var connection = new NpgsqlConnection(s.ConnectionString))
        {
            await connection.OpenAsync();
            await using var cmd = connection.CreateCommand();
            cmd.CommandText = "UPDATE scenarios SET \"Name\" = 'eski' || chr(1) || 'kayit'";
            Assert.Equal(1, await cmd.ExecuteNonQueryAsync());
        }

        using var list = await ApiClient.Json(await s.Client.GetAsync("/api/scenarios"));
        using var opened = await ApiClient.Json(await s.Client.GetAsync($"/api/scenarios/{id}"));

        Assert.Equal("eski\u0001kayit", list.RootElement[0].GetProperty("name").GetString());
        Assert.Equal("eski\u0001kayit", opened.RootElement.GetProperty("name").GetString());

        var anonymous = await StartAsync(signedIn: false);
        await using var __ = anonymous.Factory;
        Assert.Equal(HttpStatusCode.Unauthorized, (await Save(anonymous, "a\u0000b")).StatusCode);
    }
}
