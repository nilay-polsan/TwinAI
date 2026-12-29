using System.Globalization;
using System.Text.Json.Serialization;
using Twin.Application;
using Twin.Simulation;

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

public sealed record AssistantRequestDto(string? Question);

public sealed record AssistantReferenceDto(int Years, string Figure, string ValueTry);

/// <summary><see cref="HasData"/> is false for the fixed "no data" answer; <see cref="Provider"/> says who wrote the text ("fake" until a real provider exists).</summary>
public sealed record AssistantAnswerDto(string Text, IReadOnlyList<AssistantReferenceDto> References, string Source, string Provider, bool HasData);

/// <summary>Spec 0016: <see cref="Ids"/> are the selected scenarios (2-5, as text so a bad id is a clean 400), the first is the reference.</summary>
public sealed record AssistantCompareRequestDto(IReadOnlyList<string>? Ids, string? Question);

/// <summary><see cref="Scenario"/> is the letter-only label ("Senaryo A") the provider saw, never a name or an id.</summary>
public sealed record ComparisonAssistantReferenceDto(string Scenario, int Years, string Figure, string ValueTry);

public sealed record ComparisonAssistantAnswerDto(string Text, IReadOnlyList<ComparisonAssistantReferenceDto> References, string Source, string Provider, bool HasData);

// Spec 0044: a loan repayment schedule. Money and the monthly rate are strings (no rounding by JavaScript).
// Spec 0054: DueDate ("yyyy-MM-dd") is present only when the request carried a start date; otherwise the property is left out, not null.
public sealed record LoanRowDto(int Month, string InstallmentTry, string InterestTry, string PrincipalTry, string RemainingTry, [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? DueDate = null);

public sealed record LoanTotalsDto(string TotalInterestTry, string TotalPaymentTry);

// Spec 0053: one block of up to twelve months (Months is below 12 only for the last year) and the effective yearly rate, (1 + monthly rate)^12 - 1, as a ratio string.
public sealed record LoanYearDto(int Year, int Months, string InterestTry, string PrincipalTry, string PaymentTry, string EndingBalanceTry);

// Spec 0058: with simple interest the effective yearly rate is left out (it is defined for compounding) and InterestKind says "simple"; for the compound plan both are exactly as before.
public sealed record LoanScheduleDto(string Source, string Side, string Method, string MonthlyRate, IReadOnlyList<LoanRowDto> Rows, LoanTotalsDto Totals, [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? EffectiveAnnualRate, IReadOnlyList<LoanYearDto> Yearly, [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? InterestKind = null);

// Spec 0046: the age of the unpaid instalments of a loan. Money is a string; band is a stable code (current, days1To30, days31To60, days61To90, over90).
// Spec 0052: the late-interest fields exist only when a late rate was asked for (absent, never null, so a request without one gets the response it always got).
public sealed record LoanAgingBucketDto(
    string Band,
    string OverdueTry,
    int InstallmentCount,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? LateInterestTry = null);

public sealed record LoanAgingTotalsDto(
    string TotalOverdueTry,
    string NotYetDueTry,
    string RemainingPrincipalTry,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? TotalLateInterestTry = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? TotalDueWithLateInterestTry = null);

// Spec 0054: AsOfDate is present only for an aging computed with dates (then AsOfMonth is the number of instalments due that day).
public sealed record LoanAgingDto(string Source, string Side, string Method, int AsOfMonth, IReadOnlyList<LoanAgingBucketDto> Buckets, LoanAgingTotalsDto Totals, [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? AsOfDate = null);

// Spec 0051: the plan after an extra payment. Money and the monthly rate are strings; effect is shortenTerm or lowerInstallment.
public sealed record PrepaymentRowDto(int Month, string InstallmentTry, string InterestTry, string PrincipalTry, string ExtraPaymentTry, string RemainingTry);

public sealed record PrepaymentTotalsDto(string TotalInterestTry, string TotalPaymentTry, string OriginalTotalInterestTry, string OriginalTotalPaymentTry, string InterestDifferenceTry);

public sealed record LoanPrepaymentDto(string Source, string Side, string Method, string Effect, string MonthlyRate, IReadOnlyList<PrepaymentRowDto> Rows, int MonthsSaved, PrepaymentTotalsDto Totals);

public sealed record ScenarioSummaryDto(Guid Id, string Name, DateTime CreatedUtc);

// Spec 0082: a saved loan is its inputs only (canonical text, StartDate null when there is none), never a plan.
public sealed record LoanScenarioInputDto(string PrincipalTry, string Rate, string RatePeriod, string TermMonths, string Method, string InterestKind, string? StartDate);

public sealed record LoanScenarioDto(Guid Id, string Name, DateTime CreatedUtc, string Source, LoanScenarioInputDto Input);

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

    public static LoanScenarioDto ToDto(LoanScenarioDetails d) => new(
        d.Id,
        d.Name,
        d.CreatedUtc,
        d.Source.ToString(),
        new LoanScenarioInputDto(d.Input.PrincipalTry!, d.Input.Rate!, d.Input.RatePeriod!, d.Input.TermMonths!, d.Input.Method!, d.Input.InterestKind!, d.Input.StartDate));

    public static LoanScheduleDto ToDto(LoanScheduleResponse r) => new(
        r.Source.ToString(),
        r.Side,
        r.Method,
        Text(r.Schedule.MonthlyRate),
        r.Schedule.Rows.Select(row => new LoanRowDto(row.Month, Text(row.InstallmentTry), Text(row.InterestTry), Text(row.PrincipalTry), Text(row.RemainingTry), r.DueDates is null ? null : IsoDate(r.DueDates[row.Month - 1]))).ToList(),
        new LoanTotalsDto(Text(r.Schedule.TotalInterestTry), Text(r.Schedule.TotalPaymentTry)),
        r.Kind == InterestKind.Simple ? null : Text(r.Schedule.EffectiveAnnualRate),
        r.Schedule.Yearly.Select(y => new LoanYearDto(y.Year, y.Months, Text(y.InterestTry), Text(y.PrincipalTry), Text(y.PaymentTry), Text(y.EndingBalanceTry))).ToList(),
        r.Kind == InterestKind.Simple ? "simple" : null);

    public static LoanAgingDto ToDto(LoanAgingResponse r) => new(
        r.Source.ToString(),
        r.Side,
        r.Method,
        r.AsOfMonth,
        r.Aging.Buckets.Select(b => new LoanAgingBucketDto(BandCode(b.Band), Text(b.OverdueTry), b.InstallmentCount, OptionalText(b.LateInterestTry))).ToList(),
        new LoanAgingTotalsDto(
            Text(r.Aging.TotalOverdueTry),
            Text(r.Aging.NotYetDueTry),
            Text(r.Aging.RemainingPrincipalTry),
            OptionalText(r.Aging.TotalLateInterestTry),
            OptionalText(r.Aging.TotalDueWithLateInterestTry)),
        r.AsOfDate is null ? null : IsoDate(r.AsOfDate.Value));

    private static string IsoDate(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string? OptionalText(decimal? value) => value is { } v ? Text(v) : null;

    public static LoanPrepaymentDto ToDto(LoanPrepaymentResponse r) => new(
        r.Source.ToString(),
        r.Side,
        r.Method,
        r.Effect,
        Text(r.Plan.MonthlyRate),
        r.Plan.Rows.Select(row => new PrepaymentRowDto(row.Month, Text(row.InstallmentTry), Text(row.InterestTry), Text(row.PrincipalTry), Text(row.ExtraPaymentTry), Text(row.RemainingTry))).ToList(),
        r.Plan.MonthsSaved,
        new PrepaymentTotalsDto(
            Text(r.Plan.TotalInterestTry),
            Text(r.Plan.TotalPaymentTry),
            Text(r.Plan.OriginalTotalInterestTry),
            Text(r.Plan.OriginalTotalPaymentTry),
            Text(r.Plan.InterestDifferenceTry)));

    private static string BandCode(AgingBand band) => band switch
    {
        AgingBand.Current => "current",
        AgingBand.Days1To30 => "days1To30",
        AgingBand.Days31To60 => "days31To60",
        AgingBand.Days61To90 => "days61To90",
        _ => "over90",
    };

    public static SimulationDto ToDto(SimulationResponse r) => new(r.Source.ToString(), r.Points.Select(ToDto).ToList());

    public static ComparisonDto ToDto(ComparisonResult r) => new(
        r.ReferenceId,
        r.Scenarios
            .Select(c => new ComparedScenarioDto(
                ToDto(c.Scenario),
                c.DifferenceToReference?.Select(d => new DifferencePointDto(d.Years, Text(d.DifferenceTry))).ToList()))
            .ToList());

    public static AssistantAnswerDto ToDto(AssistantAnswer a) => new(
        a.Text,
        a.References.Select(r => new AssistantReferenceDto(r.Years, r.Figure.ToString().ToLowerInvariant(), Text(r.ValueTry))).ToList(),
        a.Source.ToString(),
        a.Provider,
        a.HasData);

    public static ComparisonAssistantAnswerDto ToDto(ComparisonAnswer a) => new(
        a.Text,
        a.References.Select(r => new ComparisonAssistantReferenceDto(r.Label, r.Years, r.Figure.ToString().ToLowerInvariant(), Text(r.ValueTry))).ToList(),
        a.Source.ToString(),
        a.Provider,
        a.HasData);

    public static ScenarioDto ToDto(ScenarioDetails s) => new(
        s.Id,
        s.Name,
        s.CreatedUtc,
        s.Source.ToString(),
        new ScenarioInputDto(Text(s.InitialFundTry), s.MemberCount, Text(s.MonthlyDuesTry), Text(s.DuesIncreaseRate)),
        s.Points.Select(ToDto).ToList());
}
