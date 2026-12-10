using System.Globalization;
using Twin.Application;

namespace Twin.Infrastructure.Assistant;

/// <summary>
/// The only assistant provider so far (ADR 0003): a fixed, offline answer that cites the last year's scenario fund. It is not an
/// analysis, so every answer carries the provider name <c>fake</c> and nothing here leaves the process.
/// </summary>
internal sealed class FakeAssistantClient : IAssistantClient, IComparisonAssistantClient
{
    private static readonly CultureInfo Turkish = new("tr-TR");

    public string Name => "fake";

    public Task<AssistantReply> AskAsync(AssistantPrompt prompt, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(prompt);

        var last = prompt.Facts.Points.OrderBy(p => p.Years).LastOrDefault();
        if (last is null)
        {
            return Task.FromResult(new AssistantReply("Bu senaryoda yorumlanacak bir sonuç yok.", []));
        }

        var text = $"Bu örnek senaryoda {last.Years}. yılın sonunda senaryo fonu {last.ScenarioFundSizeTry.ToString("N2", Turkish)} TRY olarak hesaplanmıştır.";
        return Task.FromResult(new AssistantReply(text, [new AssistantCitation(last.Years, AssistantFigure.Scenario, last.ScenarioFundSizeTry)]));
    }

    /// <summary>
    /// A comparison answer (spec 0016): one sentence per scenario that names its label and cites its last year's scenario fund, exactly as stored.
    /// It never says which is higher, because that would be a calculation the engine did not do.
    /// </summary>
    public Task<ComparisonReply> AskAsync(ComparisonPrompt prompt, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(prompt);

        var citations = new List<ComparisonCitation>();
        var sentences = new List<string>();
        foreach (var scenario in prompt.Scenarios)
        {
            var last = scenario.Facts.Points.OrderBy(p => p.Years).LastOrDefault();
            if (last is null)
            {
                continue;
            }

            sentences.Add($"{scenario.Label} için {last.Years}. yılın sonunda senaryo fonu {last.ScenarioFundSizeTry.ToString("N2", Turkish)} TRY olarak hesaplanmıştır.");
            citations.Add(new ComparisonCitation(scenario.Label, last.Years, AssistantFigure.Scenario, last.ScenarioFundSizeTry));
        }

        if (citations.Count == 0)
        {
            return Task.FromResult(new ComparisonReply("Bu karşılaştırmada yorumlanacak bir sonuç yok.", []));
        }

        return Task.FromResult(new ComparisonReply("Bu örnek karşılaştırmada " + string.Join(' ', sentences), citations));
    }
}
