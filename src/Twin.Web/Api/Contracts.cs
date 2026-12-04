using System.Globalization;
using Twin.Application;

namespace Twin.Web.Api;

public sealed record LoginRequest(string? Username, string? Password);

public sealed record UserDto(string Username);

public sealed record CsrfDto(string Token);

// Money and rates cross the API as strings so JavaScript never rounds them (docs/conventions.md, Data rules).
public sealed record PointDto(int Years, string BaseFundSizeTry, string ScenarioFundSizeTry, string DifferenceTry);

public sealed record SimulationDto(string Source, IReadOnlyList<PointDto> Points);

public sealed record ScenarioInputDto(string InitialFundTry, int MemberCount, string MonthlyDuesTry, string DuesIncreaseRate);

public sealed record ScenarioDto(
    Guid Id,
    string Name,
    DateTime CreatedUtc,
    string Source,
    ScenarioInputDto Input,
    IReadOnlyList<PointDto> Points);

public sealed record ScenarioSummaryDto(Guid Id, string Name, DateTime CreatedUtc);

public sealed record DifferencePointDto(int Years, string DifferenceTry);

/// <summary><see cref="DifferenceToReference"/> is null for the reference itself.</summary>
public sealed record ComparedScenarioDto(ScenarioDto Scenario, IReadOnlyList<DifferencePointDto>? DifferenceToReference);

public sealed record ComparisonDto(Guid ReferenceId, IReadOnlyList<ComparedScenarioDto> Scenarios);

internal static class Mapping
{
    /// <summary>Canonical text: trailing zeros are dropped, so a value reads the same before and after a database round trip.</summary>
    public static string Text(decimal value) => (value / 1.0000000000000000000000000000m).ToString(CultureInfo.InvariantCulture);

    public static PointDto ToDto(PointResult p) =>
        new(p.Years, Text(p.BaseFundSizeTry), Text(p.ScenarioFundSizeTry), Text(p.DifferenceTry));

    public static SimulationDto ToDto(SimulationResponse r) => new(r.Source.ToString(), r.Points.Select(ToDto).ToList());

    public static ComparisonDto ToDto(ComparisonResult r) => new(
        r.ReferenceId,
        r.Scenarios
            .Select(c => new ComparedScenarioDto(
                ToDto(c.Scenario),
                c.DifferenceToReference?.Select(d => new DifferencePointDto(d.Years, Text(d.DifferenceTry))).ToList()))
            .ToList());

    public static ScenarioDto ToDto(ScenarioDetails s) => new(
        s.Id,
        s.Name,
        s.CreatedUtc,
        s.Source.ToString(),
        new ScenarioInputDto(Text(s.InitialFundTry), s.MemberCount, Text(s.MonthlyDuesTry), Text(s.DuesIncreaseRate)),
        s.Points.Select(ToDto).ToList());
}
