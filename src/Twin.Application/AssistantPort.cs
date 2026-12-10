using Twin.Domain;

namespace Twin.Application;

/// <summary>
/// The assistant's provider (ADR 0003): a language model behind a port, so the provider can change without touching the rest.
/// The first and only adapter is a fake. The provider only ever sees an <see cref="AssistantPrompt"/>.
/// </summary>
public interface IAssistantClient
{
    /// <summary>The provider's name, shown in every answer so a fake answer is never taken for a real analysis (R-8).</summary>
    string Name { get; }

    Task<AssistantReply> AskAsync(AssistantPrompt prompt, CancellationToken cancellationToken);
}

/// <summary>Everything a provider receives: the question and the scenario's inputs and stored engine results. Nothing else (R-4).</summary>
public sealed record AssistantPrompt(string Question, AssistantFacts Facts);

public sealed record AssistantFacts(
    decimal InitialFundTry,
    int MemberCount,
    decimal MonthlyDuesTry,
    decimal DuesIncreaseRate,
    IReadOnlyList<PointResult> Points);

public enum AssistantFigure
{
    Base,
    Scenario,
    Difference,

    /// <summary>The engine's difference to the comparison's reference scenario (spec 0016); never used by the single-scenario assistant.</summary>
    DifferenceToReference,
}

/// <summary>An engine figure the answer rests on: which year, which of the three figures, its value.</summary>
public sealed record AssistantCitation(int Years, AssistantFigure Figure, decimal ValueTry);

public sealed record AssistantReply(string Text, IReadOnlyList<AssistantCitation> Citations);

/// <summary>What the user gets. <see cref="HasData"/> is false for the fixed "no data" answer: no figures, no references.</summary>
public sealed record AssistantAnswer(string Text, IReadOnlyList<AssistantCitation> References, DataSource Source, string Provider, bool HasData);

public sealed record AskAssistantRequest(Guid ScenarioId, string? Question);

/// <summary>How long a provider may take before the user is told the assistant cannot answer.</summary>
public sealed record AssistantOptions(TimeSpan Timeout);
