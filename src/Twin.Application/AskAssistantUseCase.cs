using Twin.Domain;
using Twin.Simulation;

namespace Twin.Application;

/// <summary>
/// Answers one question about one saved scenario (spec 0009). The assistant never makes up a figure: its text is checked
/// against the scenario's own inputs and stored engine results, and anything that does not hold up becomes a fixed "no data" answer.
/// It is read-only and keeps nothing: no history, no log of the question or the answer.
/// </summary>
public sealed class AskAssistantUseCase(IScenarioRepository repository, IAssistantClient client, AssistantOptions options)
{
    public const int MaxQuestionLength = 500;

    /// <summary>A longer provider text is not shown: the user gets the fixed "no data" answer.</summary>
    public const int MaxReplyLength = 4000;

    /// <summary>The fixed answer when the provider's text cannot be backed by the scenario's own figures.</summary>
    public const string NoDataText = "Bu soruyu yanıtlayacak veri yok.";

    public async Task<Result<AssistantAnswer>> ExecuteAsync(AskAssistantRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var question = request.Question?.Trim();
        if (string.IsNullOrEmpty(question))
        {
            return Fail("question", InputErrorCodes.Required);
        }

        if (question.Length > MaxQuestionLength)
        {
            return Fail("question", InputErrorCodes.QuestionTooLong);
        }

        var scenario = await repository.GetAsync(request.ScenarioId, cancellationToken);
        if (scenario is null)
        {
            return Fail("id", InputErrorCodes.NotFound);
        }

        // Only synthetic data may reach a provider (ADR 0003): anything else is refused before any provider is called.
        if (scenario.Source != DataSource.Synthetic)
        {
            return Fail("id", InputErrorCodes.AssistantRealData);
        }

        var facts = new AssistantFacts(
            scenario.InitialFundTry,
            scenario.MemberCount,
            scenario.MonthlyDuesTry,
            scenario.DuesIncreaseRate,
            scenario.Points.Select(p => new PointResult(p.Years, p.BaseFundSizeTry, p.ScenarioFundSizeTry, p.DifferenceTry)).ToList());

        AssistantReply reply;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(options.Timeout);
        try
        {
            // The token asks a provider to stop; WaitAsync enforces it for one that ignores the token and would otherwise hang the request.
            reply = await client.AskAsync(new AssistantPrompt(question, facts), timeout.Token).WaitAsync(options.Timeout, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            // Nothing of the provider's failure reaches the user or a log: no detail, no partial answer.
            return Fail("assistant", InputErrorCodes.AssistantUnavailable);
        }

        var citations = reply?.Citations ?? [];
        var holdsUp = !string.IsNullOrWhiteSpace(reply?.Text)
                      && reply!.Text.Length <= MaxReplyLength
                      && citations.Count > 0
                      && citations.All(c => c is not null && MatchesStoredResult(facts, c)) // a null element is an invalid citation, not a crash
                      && AssistantNumbers.AllNumbersAreAllowed(reply!.Text, AllowedValues(facts));

        return Result<AssistantAnswer>.Success(holdsUp
            ? new AssistantAnswer(reply!.Text, citations, scenario.Source, client.Name, HasData: true)
            : new AssistantAnswer(NoDataText, [], scenario.Source, client.Name, HasData: false));
    }

    private static Result<AssistantAnswer> Fail(string field, string code) =>
        Result<AssistantAnswer>.Failure([new ValidationError(field, code)]);

    private static bool MatchesStoredResult(AssistantFacts facts, AssistantCitation citation) =>
        facts.Points.Any(p => p.Years == citation.Years && citation.ValueTry == citation.Figure switch
        {
            AssistantFigure.Base => p.BaseFundSizeTry,
            AssistantFigure.Scenario => p.ScenarioFundSizeTry,
            AssistantFigure.Difference => p.DifferenceTry,
            _ => decimal.MinValue,
        });

    /// <summary>
    /// Every value the answer may state: the scenario's inputs (the rate also as a percentage) and the stored results with their
    /// years. A number computed from two of them (a difference, a ratio, a growth rate) is not here, so it is refused.
    /// </summary>
    internal static List<decimal> AllowedValues(AssistantFacts facts)
    {
        List<decimal> allowed =
        [
            facts.InitialFundTry,
            facts.MemberCount,
            facts.MonthlyDuesTry,
            facts.DuesIncreaseRate,
            facts.DuesIncreaseRate * 100m,
        ];
        foreach (var p in facts.Points)
        {
            allowed.AddRange([p.Years, p.BaseFundSizeTry, p.ScenarioFundSizeTry, p.DifferenceTry]);
        }

        return allowed;
    }
}
