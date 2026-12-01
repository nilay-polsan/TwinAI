using Twin.Domain;
using Twin.Simulation;

namespace Twin.Application;

/// <summary>Reads of saved scenarios: list and open.</summary>
public sealed class ScenarioQueries(IScenarioRepository repository)
{
    public Task<IReadOnlyList<ScenarioSummary>> ListAsync(CancellationToken cancellationToken) =>
        repository.ListAsync(cancellationToken);

    public async Task<Result<ScenarioDetails>> OpenAsync(Guid id, CancellationToken cancellationToken)
    {
        var scenario = await repository.GetAsync(id, cancellationToken);
        return scenario is null
            ? Result<ScenarioDetails>.Failure([new ValidationError("id", InputErrorCodes.NotFound)])
            : Result<ScenarioDetails>.Success(ToDetails(scenario));
    }

    internal static ScenarioDetails ToDetails(Scenario s) => new(
        s.Id,
        s.Name,
        s.CreatedUtc,
        s.Source,
        s.InitialFundTry,
        s.MemberCount,
        s.MonthlyDuesTry,
        s.DuesIncreaseRate,
        s.Points.Select(p => new PointResult(p.Years, p.BaseFundSizeTry, p.ScenarioFundSizeTry, p.DifferenceTry)).ToList());
}
