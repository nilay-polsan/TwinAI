using Twin.Domain;
using Twin.Simulation;

namespace Twin.Application;

/// <summary>
/// Raw loan input as the boundary receives it (spec 0044): invariant-culture numeric text, the rate as a ratio ("0.03" for 3 %),
/// <c>ratePeriod</c> "monthly" | "annual", <c>method</c> "annuity" | "equalPrincipal" | "bullet", <c>side</c> "lender" | "borrower".
/// <c>interestKind</c> (spec 0058) "compound" | "simple" is optional: left out it is compound, the plan as it always was.
/// </summary>
public sealed record LoanRequest(string? PrincipalTry, string? Rate, string? RatePeriod, string? TermMonths, string? Method, string? Side, string? StartDate = null, string? InterestKind = null);

/// <summary>
/// A computed repayment schedule; <see cref="Side"/> and the method are echoed (the side only labels the screen, it never changes a figure).
/// <see cref="DueDates"/> holds one date per row when the request carried a start date (spec 0054), otherwise it is null.
/// </summary>
public sealed record LoanScheduleResponse(DataSource Source, string Side, string Method, LoanSchedule Schedule, IReadOnlyList<DateOnly>? DueDates = null, InterestKind Kind = InterestKind.Compound);
