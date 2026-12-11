using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Twin.Application;

namespace Twin.Web.IntegrationTests;

/// <summary>
/// Spec 0022, R-6 (A-3): the application writes the scenario id, the question and the provider's text neither to the log nor to the
/// console (the framework's request line with the path is the one known exception). The log is watched by the log tests (<c>ILogger</c>); this one watches <c>Console.Out</c> and <c>Console.Error</c>, where
/// a stray <c>Console.WriteLine</c> would land. The capture is set before the application starts (the console logger takes the writers
/// when it is created) and put back at the end.
/// </summary>
[Collection(PostgresCollection.Name)]
[Trait("Category", "Integration")]
public class AssistantConsoleOutputTests(PostgresFixture postgres)
{
    private const string ScenarioName = "GizliSenaryoAdiKonsol";
    private const string Question = "KonsolSorusuGizli";
    private const string ProviderText = "SaglayiciYanitiGizliMetin";
    private const string SecondScenarioName = "GizliIkinciSenaryoAdiKonsol";
    private const string ComparisonQuestion = "KonsolKarsilastirmaSorusuGizli";
    private const string ComparisonProviderText = "SaglayiciKarsilastirmaYaniti";
    private const string Probe = "KonsolYoklamaSatiri";

    // The console logger writes from its own thread, also while the host shuts down: every write and the final read take one lock.
    private sealed class LockedWriter : TextWriter
    {
        private readonly System.Text.StringBuilder _text = new();

        public override System.Text.Encoding Encoding => System.Text.Encoding.UTF8;

        public override void Write(char value)
        {
            lock (_text)
            {
                _text.Append(value);
            }
        }

        public override void Write(string? value)
        {
            lock (_text)
            {
                _text.Append(value);
            }
        }

        public override void Write(char[] buffer, int index, int count)
        {
            lock (_text)
            {
                _text.Append(buffer, index, count);
            }
        }

        public override string ToString()
        {
            lock (_text)
            {
                return _text.ToString();
            }
        }
    }

    private sealed class ScriptedClient : IAssistantClient
    {
        public string Name => "scripted";

        // No citation: the answer is refused and the fixed no-data text goes out, so the provider's own text must not leak anywhere.
        public Task<AssistantReply> AskAsync(AssistantPrompt prompt, CancellationToken cancellationToken) =>
            Task.FromResult(new AssistantReply(ProviderText, []));
    }

    private sealed class ScriptedComparisonClient : IComparisonAssistantClient
    {
        public string Name => "scripted";

        // No citation: the comparison answer is refused too, and the provider's text must not leak.
        public Task<ComparisonReply> AskAsync(ComparisonPrompt prompt, CancellationToken cancellationToken) =>
            Task.FromResult(new ComparisonReply(ComparisonProviderText, []));
    }

    [Fact]
    public async Task AssistantRequest_WritesNothingToConsole()
    {
        var originalOut = Console.Out;
        var originalError = Console.Error;
        var captured = new LockedWriter();
        var shared = captured;
        Guid id;
        Guid secondId;
        Console.SetOut(shared);
        Console.SetError(shared);
        try
        {
            var factory = new TwinFactory(
                await postgres.CreateDatabaseAsync(),
                configureServices: services =>
                {
                    services.AddSingleton<IAssistantClient>(new ScriptedClient());
                    services.AddSingleton<IComparisonAssistantClient>(new ScriptedComparisonClient());
                });
            await using (factory)
            {
                var client = new ApiClient(factory.CreateClient());
                Assert.Equal(HttpStatusCode.OK, (await client.LoginAsync()).StatusCode);
                var saved = await client.PostAsync("/api/scenarios", new
                {
                    name = ScenarioName,
                    input = new { initialFundTry = "100000000", memberCount = "50000", monthlyDuesTry = "200", duesIncreaseRate = "0.20" },
                });
                Assert.Equal(HttpStatusCode.Created, saved.StatusCode);
                using var doc = await ApiClient.Json(saved);
                id = doc.RootElement.GetProperty("id").GetGuid();

                var response = await client.PostAsync($"/api/scenarios/{id}/assistant", new { question = Question });
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);

                // The comparison assistant is the second endpoint: two stored scenarios, one question, a refused answer.
                var second = await client.PostAsync("/api/scenarios", new
                {
                    name = SecondScenarioName,
                    input = new { initialFundTry = "100000000", memberCount = "50000", monthlyDuesTry = "200", duesIncreaseRate = "0.10" },
                });
                Assert.Equal(HttpStatusCode.Created, second.StatusCode);
                using var secondDoc = await ApiClient.Json(second);
                secondId = secondDoc.RootElement.GetProperty("id").GetGuid();
                var comparison = await client.PostAsync("/api/assistant/compare", new { ids = new[] { id.ToString(), secondId.ToString() }, question = ComparisonQuestion });
                Assert.Equal(HttpStatusCode.OK, comparison.StatusCode);

                // The probe shows that the capture sees what is written while the application runs (the check cannot pass empty).
                Console.Out.WriteLine(Probe);
                Console.Error.WriteLine(Probe);
            }
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }

        // The framework's own request line ("Request starting HTTP/1.1 POST http://localhost/api/scenarios/<id>/assistant") carries the
        // request path, and with it the id the caller sent; that line is not written by the application and is a known limit (spec 0022,
        // R-6 as amended by A-3). Everything else must be free of the id.
        var output = System.Text.RegularExpressions.Regex.Replace(
            captured.ToString(), $"/api/scenarios/{id}", "/api/scenarios/<path>", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        Assert.Equal(2, output.Split(Probe).Length - 1);
        Assert.DoesNotContain(id.ToString(), output, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(id.ToString("N"), output, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(secondId.ToString(), output, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(secondId.ToString("N"), output, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(ScenarioName, output);
        Assert.DoesNotContain(SecondScenarioName, output);
        Assert.DoesNotContain(ComparisonQuestion, output);
        Assert.DoesNotContain(ComparisonProviderText, output);
        Assert.DoesNotContain(Question, output);
        Assert.DoesNotContain(ProviderText, output);
    }
}
