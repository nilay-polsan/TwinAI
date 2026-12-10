using Twin.Simulation;

namespace Twin.Application;

/// <summary>Spec 0016: answers one question about a comparison of 2-5 saved scenarios (skeleton: the body comes after the red tests).</summary>
public sealed class AskComparisonAssistantUseCase(CompareScenariosUseCase compare, IComparisonAssistantClient client, AssistantOptions options)
{
    public Task<Result<ComparisonAnswer>> ExecuteAsync(AskComparisonRequest request, CancellationToken cancellationToken)
    {
        _ = (compare, client, options, request, cancellationToken);
        throw new NotImplementedException();
    }
}
