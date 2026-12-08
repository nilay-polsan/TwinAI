using System.Net;
using System.Text.Json;

namespace Twin.Web.IntegrationTests;

[Collection(PostgresCollection.Name)]
[Trait("Category", "Integration")]
public class ApiTests(PostgresFixture postgres)
{
    private static readonly object Reference = new { initialFundTry = "100000000", memberCount = "50000", monthlyDuesTry = "200", duesIncreaseRate = "0.20" };

    private static object WithInput(object name, object input) => new { name, input };

    private async Task<(TwinFactory Factory, ApiClient Client)> StartAsync(bool signedIn = true)
    {
        var factory = new TwinFactory(await postgres.CreateDatabaseAsync());
        var client = new ApiClient(factory.CreateClient());
        if (signedIn)
        {
            Assert.Equal(HttpStatusCode.OK, (await client.LoginAsync()).StatusCode);
        }

        return (factory, client);
    }

    private static decimal[] Column(JsonElement points, string property) =>
        points.EnumerateArray().Select(p => decimal.Parse(p.GetProperty(property).GetString()!, System.Globalization.CultureInfo.InvariantCulture)).ToArray();

    // --- AC-1, AC-2, AC-3: sign-in, default-deny, sign-out ------------------------------------------------------

    [Fact]
    public async Task Api_Without_A_Session_Returns_401_And_No_Data_For_Every_Protected_Endpoint()
    {
        var (factory, client) = await StartAsync(signedIn: false);
        await using var _ = factory;

        foreach (var url in new[] { "/api/auth/me", "/api/scenarios", $"/api/scenarios/{Guid.NewGuid()}" })
        {
            var response = await client.GetAsync(url);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.DoesNotContain("name", await response.Content.ReadAsStringAsync());
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync("/api/simulate", Reference)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync("/api/scenarios", WithInput("X", Reference))).StatusCode);
    }

    [Fact]
    public async Task Api_Login_With_Valid_Credentials_Opens_A_Session()
    {
        var (factory, client) = await StartAsync(signedIn: false);
        await using var _ = factory;

        var login = await client.LoginAsync();
        var me = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        using var doc = await ApiClient.Json(me);
        Assert.Equal("admin", doc.RootElement.GetProperty("username").GetString());
    }

    [Fact]
    public async Task Api_Login_Gives_The_Same_Answer_For_A_Wrong_Username_And_A_Wrong_Password()
    {
        var (factory, client) = await StartAsync(signedIn: false);
        await using var _ = factory;

        var wrongPassword = await client.LoginAsync("admin", "not-the-password");
        var wrongUser = await client.LoginAsync("nobody", TwinFactory.AdminPassword);
        var empty = await client.PostAsync("/api/auth/login", new { username = "", password = "" });

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, wrongUser.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, empty.StatusCode);
        using var a = await ApiClient.Json(wrongPassword);
        using var b = await ApiClient.Json(wrongUser);
        Assert.Equal(a.RootElement.GetProperty("title").GetString(), b.RootElement.GetProperty("title").GetString());
        Assert.Equal(a.RootElement.GetProperty("status").GetInt32(), b.RootElement.GetProperty("status").GetInt32());
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Api_After_Logout_Protected_Content_Is_Unreachable_Until_Signing_In_Again()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/scenarios")).StatusCode);

        var logout = await client.PostAsync("/api/auth/logout", null);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/scenarios")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Api_State_Changing_Requests_Without_An_Antiforgery_Token_Are_Rejected()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var simulate = await client.PostAsync("/api/simulate", Reference, withCsrf: false);
        var login = await client.PostAsync("/api/auth/login", new { username = "admin", password = TwinFactory.AdminPassword }, withCsrf: false);

        Assert.Equal(HttpStatusCode.BadRequest, simulate.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, login.StatusCode);
    }

    // --- AC-4, AC-5, AC-6, AC-8, AC-9: results come from the engine ---------------------------------------------

    [Fact]
    public async Task Api_Simulate_Reference_Case_Matches_The_Hand_Calculated_Figures_And_Is_Labelled_Synthetic()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.PostAsync("/api/simulate", Reference);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var doc = await ApiClient.Json(response);
        var points = doc.RootElement.GetProperty("points");
        Assert.Equal("Synthetic", doc.RootElement.GetProperty("source").GetString());
        Assert.Equal([1, 3, 5], points.EnumerateArray().Select(p => p.GetProperty("years").GetInt32()));
        Assert.Equal([220_000_000m, 460_000_000m, 700_000_000m], Column(points, "baseFundSizeTry"));
        Assert.Equal([244_000_000m, 532_000_000m, 820_000_000m], Column(points, "scenarioFundSizeTry"));
        Assert.Equal([24_000_000m, 72_000_000m, 120_000_000m], Column(points, "differenceTry"));
    }

    [Fact]
    public async Task Api_Simulate_Zero_Increase_Gives_Scenario_Equal_To_Base()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.PostAsync("/api/simulate", new { initialFundTry = "100000000", memberCount = "50000", monthlyDuesTry = "200", duesIncreaseRate = "0" });

        using var doc = await ApiClient.Json(response);
        var points = doc.RootElement.GetProperty("points");
        Assert.Equal(Column(points, "baseFundSizeTry"), Column(points, "scenarioFundSizeTry"));
        Assert.All(Column(points, "differenceTry"), d => Assert.Equal(0m, d));
    }

    [Theory]
    [InlineData("0", "0", "200", "0.20", 0.0)] // no members: fund stays at the initial value
    [InlineData("0", "3", "0.10", "0", 3.6)] // kuruş precision: 3 members x 0.10 x 12 (AC-8)
    public async Task Api_Simulate_Boundary_And_Precision_Cases(string fund, string members, string dues, string rate, double expectedYear1)
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.PostAsync("/api/simulate", new { initialFundTry = fund, memberCount = members, monthlyDuesTry = dues, duesIncreaseRate = rate });

        using var doc = await ApiClient.Json(response);
        var first = Column(doc.RootElement.GetProperty("points"), "scenarioFundSizeTry")[0];
        Assert.Equal((decimal)expectedYear1, first);
    }

    [Fact]
    public async Task Api_Simulate_Is_Deterministic()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var first = await (await client.PostAsync("/api/simulate", Reference)).Content.ReadAsStringAsync();
        var second = await (await client.PostAsync("/api/simulate", Reference)).Content.ReadAsStringAsync();

        Assert.Equal(first, second);
    }

    // --- AC-7: invalid input is rejected server-side with Turkish messages --------------------------------------

    [Theory]
    [InlineData("memberCount", "-1", "outOfRange")]
    [InlineData("memberCount", "10000001", "outOfRange")]
    [InlineData("memberCount", "1.5", "notAnInteger")]
    [InlineData("memberCount", "", "required")]
    [InlineData("duesIncreaseRate", "-0.51", "outOfRange")]
    [InlineData("duesIncreaseRate", "2.01", "outOfRange")]
    [InlineData("duesIncreaseRate", "0.20001", "tooManyDecimals")]
    [InlineData("monthlyDuesTry", "-1", "outOfRange")]
    [InlineData("monthlyDuesTry", "10.001", "tooManyDecimals")]
    [InlineData("monthlyDuesTry", "abc", "notANumber")]
    [InlineData("initialFundTry", "-5", "outOfRange")]
    [InlineData("initialFundTry", "1.234", "tooManyDecimals")]
    public async Task Api_Simulate_Rejects_Invalid_Input_Next_To_The_Right_Field(string property, string value, string code)
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;
        var input = new Dictionary<string, string>
        {
            ["initialFundTry"] = "100000000",
            ["memberCount"] = "50000",
            ["monthlyDuesTry"] = "200",
            ["duesIncreaseRate"] = "0.20",
        };
        input[property] = value;

        var response = await client.PostAsync("/api/simulate", input);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var doc = await ApiClient.Json(response);
        var field = property switch { "initialFundTry" => "initialFund", "monthlyDuesTry" => "monthlyDues", _ => property };
        Assert.Equal(code, doc.RootElement.GetProperty("codes").GetProperty(field)[0].GetString());
        var message = doc.RootElement.GetProperty("errors").GetProperty(field)[0].GetString()!;
        Assert.True(message.Length > 5 && message.EndsWith('.'), message); // a Turkish sentence, never a raw code
        Assert.False(doc.RootElement.TryGetProperty("points", out var points), points.ToString());
    }

    // Spec 0008 (B-15): a plus-signed number is refused on a direct call, for simulate and for save; save stores nothing.
    [Theory]
    [InlineData("initialFundTry", "+100000000")]
    [InlineData("memberCount", "+50000")]
    [InlineData("monthlyDuesTry", "+200")]
    [InlineData("duesIncreaseRate", "+0.20")]
    public async Task Api_Rejects_A_Plus_Signed_Number_On_Simulate_And_Save_And_Stores_Nothing(string property, string value)
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;
        var input = new Dictionary<string, string>
        {
            ["initialFundTry"] = "100000000",
            ["memberCount"] = "50000",
            ["monthlyDuesTry"] = "200",
            ["duesIncreaseRate"] = "0.20",
        };
        input[property] = value;
        var field = property switch { "initialFundTry" => "initialFund", "monthlyDuesTry" => "monthlyDues", _ => property };

        var simulate = await client.PostAsync("/api/simulate", input);
        var save = await client.PostAsync("/api/scenarios", new { name = "Artı", input });

        foreach (var response in new[] { simulate, save })
        {
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            using var doc = await ApiClient.Json(response);
            Assert.Equal("notANumber", doc.RootElement.GetProperty("codes").GetProperty(field)[0].GetString());
        }

        using var list = await ApiClient.Json(await client.GetAsync("/api/scenarios"));
        Assert.Equal(0, list.RootElement.GetArrayLength());
    }

    // --- AC-10, AC-11, AC-15: save, list, open, restart ----------------------------------------------------------

    [Fact]
    public async Task Api_Saved_Scenario_Appears_In_The_List_And_Reopens_Unchanged_After_A_Restart()
    {
        var connectionString = await postgres.CreateDatabaseAsync();
        Guid id;
        string savedJson;
        await using (var first = new TwinFactory(connectionString))
        {
            var client = new ApiClient(first.CreateClient());
            await client.LoginAsync();
            var save = await client.PostAsync("/api/scenarios", WithInput("Referans", Reference));
            Assert.Equal(HttpStatusCode.Created, save.StatusCode);
            savedJson = await save.Content.ReadAsStringAsync();
            id = JsonDocument.Parse(savedJson).RootElement.GetProperty("id").GetGuid();
        }

        // "Restart": a brand-new application instance on the same database.
        await using var second = new TwinFactory(connectionString);
        var again = new ApiClient(second.CreateClient());
        await again.LoginAsync();

        using var list = await ApiClient.Json(await again.GetAsync("/api/scenarios"));
        using var opened = await ApiClient.Json(await again.GetAsync($"/api/scenarios/{id}"));

        Assert.Equal(["Referans"], list.RootElement.EnumerateArray().Select(s => s.GetProperty("name").GetString()));
        Assert.Equal(savedJson, opened.RootElement.GetRawText());
        Assert.Equal("Synthetic", opened.RootElement.GetProperty("source").GetString());
        Assert.Equal(50000, opened.RootElement.GetProperty("input").GetProperty("memberCount").GetInt32());
        Assert.Equal([244_000_000m, 532_000_000m, 820_000_000m], Column(opened.RootElement.GetProperty("points"), "scenarioFundSizeTry"));
    }

    [Fact]
    public async Task Api_Opening_An_Unknown_Scenario_Returns_404()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/scenarios/{Guid.NewGuid()}")).StatusCode);
    }

    // F3 at the API: a save body without "input" is a field-error answer, not a 500.
    [Fact]
    public async Task Api_Save_Without_An_Input_Is_A_400_With_Required_Field_Errors()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.PostAsync("/api/scenarios", new { name = "Girdisiz" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var doc = await ApiClient.Json(response);
        var codes = doc.RootElement.GetProperty("codes");
        Assert.Equal("required", codes.GetProperty("initialFund")[0].GetString());
        Assert.Equal("required", codes.GetProperty("memberCount")[0].GetString());
        using var list = await ApiClient.Json(await client.GetAsync("/api/scenarios"));
        Assert.Equal(0, list.RootElement.GetArrayLength());
    }

    // F2 at the API: "1.000" typed for one thousand is rejected, not read as 1.
    [Fact]
    public async Task Api_Simulate_Rejects_Money_Typed_With_Zero_Decimals_Beyond_Two()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.PostAsync("/api/simulate", new { initialFundTry = "100000000", memberCount = "50000", monthlyDuesTry = "1.000", duesIncreaseRate = "0.20" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var doc = await ApiClient.Json(response);
        Assert.Equal("tooManyDecimals", doc.RootElement.GetProperty("codes").GetProperty("monthlyDues")[0].GetString());
    }

    // F9: a large but valid amount keeps every digit through the engine, JSON text and the numeric(38,6) column.
    [Theory]
    [InlineData("1000000000000")] // the upper bound
    [InlineData("999999999999.99")]
    public async Task Api_Large_Valid_Amount_Keeps_Every_Digit_Through_Simulate_Save_And_Open(string fund)
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;
        var input = new { initialFundTry = fund, memberCount = "0", monthlyDuesTry = "0", duesIncreaseRate = "0" };

        using var simulated = await ApiClient.Json(await client.PostAsync("/api/simulate", input));
        Assert.Equal(fund, simulated.RootElement.GetProperty("points")[0].GetProperty("scenarioFundSizeTry").GetString());

        var saved = await client.PostAsync("/api/scenarios", WithInput("Büyük", input));
        Assert.Equal(HttpStatusCode.Created, saved.StatusCode);
        using var created = await ApiClient.Json(saved);
        var id = created.RootElement.GetProperty("id").GetString();
        using var opened = await ApiClient.Json(await client.GetAsync($"/api/scenarios/{id}"));
        Assert.Equal(fund, opened.RootElement.GetProperty("points")[2].GetProperty("scenarioFundSizeTry").GetString());
    }

    // F12: amounts above 1e12 TRY are out of range, so a saved scenario can always be opened again.
    [Fact]
    public async Task Api_Simulate_Rejects_An_Amount_Above_The_Upper_Bound()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.PostAsync("/api/simulate", new { initialFundTry = "79228162514264337593543950335", memberCount = "0", monthlyDuesTry = "0", duesIncreaseRate = "0" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var doc = await ApiClient.Json(response);
        Assert.Equal("outOfRange", doc.RootElement.GetProperty("codes").GetProperty("initialFund")[0].GetString());
    }

    // F12: the largest allowed input saves and reopens with every digit (the biggest result is about 1.8e21).
    [Fact]
    public async Task Api_Largest_Allowed_Input_Saves_And_Reopens_With_Every_Digit()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;
        var input = new { initialFundTry = "1000000000000", memberCount = "10000000", monthlyDuesTry = "999999999999.99", duesIncreaseRate = "2" };

        using var simulated = await ApiClient.Json(await client.PostAsync("/api/simulate", input));
        var expected = simulated.RootElement.GetProperty("points")[2].GetProperty("scenarioFundSizeTry").GetString();

        var saved = await client.PostAsync("/api/scenarios", WithInput("En büyük", input));
        Assert.Equal(HttpStatusCode.Created, saved.StatusCode);
        using var created = await ApiClient.Json(saved);
        using var opened = await ApiClient.Json(await client.GetAsync($"/api/scenarios/{created.RootElement.GetProperty("id").GetString()}"));
        Assert.Equal(expected, opened.RootElement.GetProperty("points")[2].GetProperty("scenarioFundSizeTry").GetString());
    }

    [Theory]
    [InlineData("", "nameRequired")]
    [InlineData("   ", "nameRequired")]
    public async Task Api_Save_Rejects_An_Empty_Name(string name, string code)
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.PostAsync("/api/scenarios", WithInput(name, Reference));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var doc = await ApiClient.Json(response);
        Assert.Equal(code, doc.RootElement.GetProperty("codes").GetProperty("name")[0].GetString());
        using var list = await ApiClient.Json(await client.GetAsync("/api/scenarios"));
        Assert.Equal(0, list.RootElement.GetArrayLength());
    }

    [Fact]
    public async Task Api_Save_Accepts_A_100_Character_Name_Rejects_101_And_Rejects_A_Taken_Name_Without_Changing_The_Original()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var tooLong = await client.PostAsync("/api/scenarios", WithInput(new string('a', 101), Reference));
        var exact = await client.PostAsync("/api/scenarios", WithInput(new string('a', 100), Reference));
        var taken = await client.PostAsync("/api/scenarios", WithInput(new string('a', 100), new { initialFundTry = "1", memberCount = "1", monthlyDuesTry = "1", duesIncreaseRate = "0" }));

        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
        Assert.Equal(HttpStatusCode.Created, exact.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, taken.StatusCode);
        using var takenDoc = await ApiClient.Json(taken);
        Assert.Equal("nameTaken", takenDoc.RootElement.GetProperty("codes").GetProperty("name")[0].GetString());
        using var list = await ApiClient.Json(await client.GetAsync("/api/scenarios"));
        Assert.Equal(1, list.RootElement.GetArrayLength());
        var id = list.RootElement[0].GetProperty("id").GetGuid();
        using var stored = await ApiClient.Json(await client.GetAsync($"/api/scenarios/{id}"));
        Assert.Equal(50000, stored.RootElement.GetProperty("input").GetProperty("memberCount").GetInt32());
    }

    // --- hardening ------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Api_Unknown_Api_Path_Is_404_Not_The_Single_Page_App_And_Security_Headers_Are_Set()
    {
        var (factory, client) = await StartAsync();
        await using var _ = factory;

        var response = await client.GetAsync("/api/does-not-exist");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Contains("no-store", response.Headers.CacheControl!.ToString());
        Assert.Contains("default-src 'self'", response.Headers.GetValues("Content-Security-Policy").Single());
    }

    // F-V1: the single-page app is served by Twin.Web itself. The SPA fallback must not swallow the bundle
    // (it answered /assets/*.js with index.html, so the browser showed a blank page).
    [Fact]
    public async Task Web_Serves_The_Bundle_As_Real_Files_And_Falls_Back_To_The_App_Only_For_Page_Routes()
    {
        var webRoot = Path.Combine(Path.GetTempPath(), "twin-webroot-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(webRoot, "assets"));
        await File.WriteAllTextAsync(Path.Combine(webRoot, "index.html"), "<!doctype html><title>spa</title>");
        await File.WriteAllTextAsync(Path.Combine(webRoot, "assets", "index-abc123.js"), "console.log('bundle');");
        await File.WriteAllTextAsync(Path.Combine(webRoot, "assets", "index-abc123.css"), "body{margin:0}");
        try
        {
            await using var factory = new TwinFactory(await postgres.CreateDatabaseAsync(), webRoot: webRoot);
            using var http = factory.CreateClient();

            var script = await http.GetAsync("/assets/index-abc123.js");
            Assert.Equal(HttpStatusCode.OK, script.StatusCode);
            Assert.Equal("text/javascript", script.Content.Headers.ContentType!.MediaType);
            Assert.Equal("console.log('bundle');", await script.Content.ReadAsStringAsync());

            var style = await http.GetAsync("/assets/index-abc123.css");
            Assert.Equal("text/css", style.Content.Headers.ContentType!.MediaType);

            foreach (var route in new[] { "/", "/login", "/simulation/anything" })
            {
                var page = await http.GetAsync(route);
                Assert.Equal(HttpStatusCode.OK, page.StatusCode);
                Assert.Equal("text/html", page.Content.Headers.ContentType!.MediaType);
                Assert.Contains("<!doctype html>", await page.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
            }
        }
        finally
        {
            Directory.Delete(webRoot, recursive: true);
        }
    }

    // B-9: a path that names a file (a dot in its last segment) but has no file never answers with the app's HTML:
    // a browser holding an old hashed bundle name would otherwise receive HTML where it expected a script.
    // Signed in it is 404; anonymous it stays 401 (default-deny: no endpoint matches, the fallback policy applies).
    [Theory]
    [InlineData("/assets/missing.js")]
    [InlineData("/favicon.ico")]
    [InlineData("/assets/old-1a2b3c.css")]
    [InlineData("/.well-known/security.txt")]
    [InlineData("/a/b.c")]
    [InlineData("/login.")]
    [InlineData("/api/yok")]
    public async Task Web_Answers_404_For_A_Missing_File_Or_Api_Path_Instead_Of_The_App(string path)
    {
        var webRoot = await CreateWebRootAsync();
        try
        {
            await using var factory = new TwinFactory(await postgres.CreateDatabaseAsync(), webRoot: webRoot);
            var signedIn = new ApiClient(factory.CreateClient());
            Assert.Equal(HttpStatusCode.OK, (await signedIn.LoginAsync()).StatusCode);
            using var anonymous = factory.CreateClient();

            var signedInResponse = await signedIn.GetAsync(path);
            var anonymousResponse = await anonymous.GetAsync(path);

            Assert.Equal(HttpStatusCode.NotFound, signedInResponse.StatusCode);
            Assert.DoesNotContain("<!doctype html>", await signedInResponse.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
            Assert.Equal(HttpStatusCode.Unauthorized, anonymousResponse.StatusCode);
            Assert.DoesNotContain("<!doctype html>", await anonymousResponse.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            Directory.Delete(webRoot, recursive: true);
        }
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/login")]
    [InlineData("/compare")]
    [InlineData("/unknown-page")]
    [InlineData("/a.b/c")]
    [InlineData("/apix")]
    public async Task Web_Still_Serves_The_App_For_Page_Routes(string path)
    {
        var webRoot = await CreateWebRootAsync();
        try
        {
            await using var factory = new TwinFactory(await postgres.CreateDatabaseAsync(), webRoot: webRoot);
            using var http = factory.CreateClient();

            var page = await http.GetAsync(path);

            Assert.Equal(HttpStatusCode.OK, page.StatusCode);
            Assert.Equal("text/html", page.Content.Headers.ContentType!.MediaType);
            Assert.Contains("<!doctype html>", await page.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            Directory.Delete(webRoot, recursive: true);
        }
    }

    private static async Task<string> CreateWebRootAsync()
    {
        var webRoot = Path.Combine(Path.GetTempPath(), "twin-webroot-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(webRoot, "assets"));
        await File.WriteAllTextAsync(Path.Combine(webRoot, "index.html"), "<!doctype html><title>spa</title>");
        await File.WriteAllTextAsync(Path.Combine(webRoot, "assets", "index-abc123.js"), "console.log('bundle');");
        return webRoot;
    }
}
