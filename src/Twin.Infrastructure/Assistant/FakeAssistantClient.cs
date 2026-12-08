using System.Globalization;
using Twin.Application;

namespace Twin.Infrastructure.Assistant;

/// <summary>
/// The only assistant provider so far (ADR 0003): a fixed, offline answer that cites the last year's scenario fund. It is not an
/// analysis, so every answer carries the provider name <c>fake</c> and nothing here leaves the process.
/// </summary>
internal sealed class FakeAssistantClient : IAssistantClient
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
}
