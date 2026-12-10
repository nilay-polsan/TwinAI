using Twin.Domain;
using Twin.Simulation;

namespace Twin.Application;

/// <summary>
/// The comparison side of the assistant's provider port (ADR 0003, spec 0016): a separate port so the single-scenario port and its
/// implementations stay as they are. The provider only ever sees a <see cref="ComparisonPrompt"/>: labels, never names or ids.
/// </summary>
public interface IComparisonAssistantClient
{
    /// <summary>The provider's name, shown in every answer so a fake answer is never taken for a real analysis.</summary>
    string Name { get; }

    Task<ComparisonReply> AskAsync(ComparisonPrompt prompt, CancellationToken cancellationToken);
}

/// <summary>One selected scenario as the provider sees it: a letter-only label, its inputs and stored results, and the engine's difference to the reference.</summary>
public sealed record ComparisonScenarioFacts(string Label, AssistantFacts Facts, IReadOnlyList<DifferencePoint>? DifferenceToReference);

/// <summary>Everything a provider receives for a comparison question: the question and the labelled scenarios, the first is the reference. Nothing else.</summary>
public sealed record ComparisonPrompt(string Question, IReadOnlyList<ComparisonScenarioFacts> Scenarios);

/// <summary>An engine figure the answer rests on: which scenario (by label), which year, which figure, its value.</summary>
public sealed record ComparisonCitation(string Label, int Years, AssistantFigure Figure, decimal ValueTry);

public sealed record ComparisonReply(string Text, IReadOnlyList<ComparisonCitation> Citations);

/// <summary>What the user gets. <see cref="HasData"/> is false for the fixed "no data" answer: no figures, no references.</summary>
public sealed record ComparisonAnswer(string Text, IReadOnlyList<ComparisonCitation> References, DataSource Source, string Provider, bool HasData);

public sealed record AskComparisonRequest(IReadOnlyList<Guid> Ids, string? Question);
