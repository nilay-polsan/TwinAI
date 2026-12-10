using Twin.Domain;
using Twin.Simulation;

namespace Twin.Application;

/// <summary>
/// Answers one question about a comparison of 2-5 saved scenarios (spec 0016). Like the single-scenario assistant, it never makes up a figure:
/// its text is checked against the selected scenarios' own inputs, stored engine results and the engine's differences to the reference
/// (the first selected scenario), and anything that does not hold up becomes the fixed "no data" answer. The provider sees letter-only
/// labels ("Senaryo A", "Senaryo B"), never a name or an id. It is read-only and keeps nothing.
/// </summary>
public sealed class AskComparisonAssistantUseCase(CompareScenariosUseCase compare, IComparisonAssistantClient client, AssistantOptions options)
{
    public async Task<Result<ComparisonAnswer>> ExecuteAsync(AskComparisonRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Ids);

        var question = request.Question?.Trim();
        if (string.IsNullOrEmpty(question))
        {
            return Fail("question", InputErrorCodes.Required);
        }

        if (question.Length > AskAssistantUseCase.MaxQuestionLength)
        {
            return Fail("question", InputErrorCodes.QuestionTooLong);
        }

        // The selection rules and "not found" are the comparison's own (spec 0002); the engine's differences come from there too.
        var compared = await compare.ExecuteAsync(request.Ids, null, cancellationToken);
        if (!compared.IsSuccess)
        {
            return Result<ComparisonAnswer>.Failure(compared.Errors);
        }

        var scenarios = compared.Value!.Scenarios;

        // Only synthetic data may reach a provider (ADR 0003): one real scenario in the selection refuses all of it, before any provider call.
        if (scenarios.Any(s => s.Scenario.Source != DataSource.Synthetic))
        {
            return Fail("ids", InputErrorCodes.AssistantRealData);
        }

        var facts = scenarios
            .Select((s, i) => new ComparisonScenarioFacts(Label(i), ToFacts(s.Scenario), s.DifferenceToReference))
            .ToList();

        ComparisonReply reply;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(options.Timeout);
        try
        {
            // The token asks a provider to stop; WaitAsync enforces it for one that ignores the token and would otherwise hang the request.
            reply = await client.AskAsync(new ComparisonPrompt(question, facts), timeout.Token).WaitAsync(options.Timeout, cancellationToken);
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
                      && reply!.Text.Length <= AskAssistantUseCase.MaxReplyLength
                      && citations.Count > 0
                      && citations.All(c => c is not null && MatchesStoredResult(facts, c)) // a null element is an invalid citation, not a crash
                      && AssistantNumbers.AllNumbersAreAllowed(reply!.Text, AllowedValues(facts));

        return Result<ComparisonAnswer>.Success(holdsUp
            ? new ComparisonAnswer(reply!.Text, citations, DataSource.Synthetic, client.Name, HasData: true)
            : new ComparisonAnswer(AskAssistantUseCase.NoDataText, [], DataSource.Synthetic, client.Name, HasData: false));
    }

    /// <summary>"Senaryo A" for the first selected (the reference), "Senaryo B" for the second, and so on: letters only, so a label is never read as a number.</summary>
    private static string Label(int index) => $"Senaryo {(char)('A' + index)}";

    private static AssistantFacts ToFacts(ScenarioDetails s) => new(
        s.InitialFundTry,
        s.MemberCount,
        s.MonthlyDuesTry,
        s.DuesIncreaseRate,
        s.Points.Select(p => new PointResult(p.Years, p.BaseFundSizeTry, p.ScenarioFundSizeTry, p.DifferenceTry)).ToList());

    private static Result<ComparisonAnswer> Fail(string field, string code) =>
        Result<ComparisonAnswer>.Failure([new ValidationError(field, code)]);

    /// <summary>A citation holds when its label names a selected scenario and its year and figure carry exactly the stored (or engine) value.</summary>
    private static bool MatchesStoredResult(IReadOnlyList<ComparisonScenarioFacts> facts, ComparisonCitation citation)
    {
        var scenario = facts.FirstOrDefault(f => f.Label == citation.Label);
        if (scenario is null)
        {
            return false;
        }

        if (citation.Figure == AssistantFigure.DifferenceToReference)
        {
            return scenario.DifferenceToReference?.Any(d => d.Years == citation.Years && d.DifferenceTry == citation.ValueTry) == true;
        }

        return scenario.Facts.Points.Any(p => p.Years == citation.Years && citation.ValueTry == citation.Figure switch
        {
            AssistantFigure.Base => p.BaseFundSizeTry,
            AssistantFigure.Scenario => p.ScenarioFundSizeTry,
            AssistantFigure.Difference => p.DifferenceTry,
            _ => decimal.MinValue,
        });
    }

    /// <summary>Every value the answer may state: the union of each selected scenario's allowed values and the engine's differences to the reference. A value of a scenario that was not selected, or a difference between two non-reference scenarios, is not here.</summary>
    private static List<decimal> AllowedValues(IReadOnlyList<ComparisonScenarioFacts> facts)
    {
        var allowed = new List<decimal>();
        foreach (var f in facts)
        {
            allowed.AddRange(AskAssistantUseCase.AllowedValues(f.Facts));
            allowed.AddRange(f.DifferenceToReference?.Select(d => d.DifferenceTry) ?? []);
        }

        return allowed;
    }
}
