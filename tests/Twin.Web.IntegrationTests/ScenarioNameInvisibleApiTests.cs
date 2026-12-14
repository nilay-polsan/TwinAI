using System.Net;
using System.Net.Http.Json;
using Npgsql;

namespace Twin.Web.IntegrationTests;

/// <summary>Spec 0025: the save endpoint refuses a scenario name with an invisible format character, never a 500, never stores it.</summary>
[Collection(PostgresCollection.Name)]
[Trait("Category", "Integration")]
public class ScenarioNameInvisibleApiTests(PostgresFixture postgres)
{
    private static readonly object Reference = new { initialFundTry = "100000000", memberCount = "50000", monthlyDuesTry = "200", duesIncreaseRate = "0.20" };

    private sealed record Session(TwinFactory Factory, ApiClient Client, string ConnectionString);

    private async Task<Session> StartAsync(bool signedIn = true)
    {
        var connectionString = await postgres.CreateDatabaseAsync();
        var factory = new TwinFactory(connectionString);
        var client = new ApiClient(factory.CreateClient());
        if (signedIn)
        {
            Assert.Equal(HttpStatusCode.OK, (await client.LoginAsync()).StatusCode);
        }

        return new Session(factory, client, connectionString);
    }

    private static Task<HttpResponseMessage> Save(Session s, string name) => s.Client.PostAsync("/api/scenarios", new { name, input = Reference });

    // CB-1, CB-2
    [Theory]
    [InlineData("a\u200bb")]
    [InlineData("a\u202eb")]
    [InlineData("a\u2028b")]
    [InlineData("a\u2029b")]
    [InlineData("\u200bAd")]
    public async Task Save_Rejects_An_Invisible_Character_Name_With_A_400_And_Stores_Nothing(string name)
    {
        var s = await StartAsync();
        await using var _ = s.Factory;

        var response = await Save(s, name);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var doc = await ApiClient.Json(response);
        Assert.Equal("nameInvisibleCharacters", doc.RootElement.GetProperty("codes").GetProperty("name")[0].GetString());
        Assert.Equal("Senaryo adı görünmez biçim karakteri içeremez.", doc.RootElement.GetProperty("errors").GetProperty("name")[0].GetString());
        using var list = await ApiClient.Json(await s.Client.GetAsync("/api/scenarios"));
        Assert.Equal(0, list.RootElement.GetArrayLength());
    }

    // PB-2: a joiner emoji name saves and reopens unchanged.
    [Fact]
    public async Task A_Joiner_Emoji_Name_Saves_And_Reopens_Unchanged()
    {
        var s = await StartAsync();
        await using var _ = s.Factory;
        const string name = "Aile 👨\u200d👩\u200d👧";

        var response = await Save(s, name);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var saved = await ApiClient.Json(response);
        using var opened = await ApiClient.Json(await s.Client.GetAsync($"/api/scenarios/{saved.RootElement.GetProperty("id").GetString()}"));
        Assert.Equal(name, opened.RootElement.GetProperty("name").GetString());
    }

    // PB-2: an already stored name with an invisible character still lists and opens; a missing session is still a 401.
    [Fact]
    public async Task A_Stored_Name_With_An_Invisible_Character_Still_Lists_And_Opens_And_A_Session_Is_Still_Required()
    {
        var s = await StartAsync();
        await using var _ = s.Factory;
        using var saved = await ApiClient.Json(await Save(s, "Eski ad"));
        var id = saved.RootElement.GetProperty("id").GetString()!;
        await using (var connection = new NpgsqlConnection(s.ConnectionString))
        {
            await connection.OpenAsync();
            await using var cmd = connection.CreateCommand();
            cmd.CommandText = "UPDATE scenarios SET \"Name\" = 'eski' || chr(8203) || 'kayit'";
            Assert.Equal(1, await cmd.ExecuteNonQueryAsync());
        }

        using var list = await ApiClient.Json(await s.Client.GetAsync("/api/scenarios"));
        using var opened = await ApiClient.Json(await s.Client.GetAsync($"/api/scenarios/{id}"));

        Assert.Equal("eski\u200bkayit", list.RootElement[0].GetProperty("name").GetString());
        Assert.Equal("eski\u200bkayit", opened.RootElement.GetProperty("name").GetString());

        var anonymous = await StartAsync(signedIn: false);
        await using var __ = anonymous.Factory;
        Assert.Equal(HttpStatusCode.Unauthorized, (await Save(anonymous, "a\u200bb")).StatusCode);
    }
}
