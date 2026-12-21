using Twin.Domain;
using Twin.Simulation;

namespace Twin.Application;

/// <summary>
/// Raw aging input as the boundary receives it (spec 0046): the loan fields of <see cref="LoanRequest"/> plus <c>asOfMonth</c> (the month "today" is the end of,
/// 0 to the term) and <c>paidTry</c> (everything paid so far), invariant-culture numeric text.
/// </summary>
public sealed record LoanAgingRequest(string? PrincipalTry, string? Rate, string? RatePeriod, string? TermMonths, string? Method, string? Side, string? AsOfMonth, string? PaidTry);

/// <summary>The age bands of a loan at a month; the side and the method are echoed (the side only labels the screen).</summary>
public sealed record LoanAgingResponse(DataSource Source, string Side, string Method, int AsOfMonth, LoanAging Aging);

/// <summary>Parses an aging request and runs <see cref="LoanEngine.Aging"/>. Every figure comes from the engine (domain invariant).</summary>
public sealed class LoanAgingUseCase
{
    public Result<LoanAgingResponse> Execute(LoanAgingRequest? request)
    {
        request ??= new LoanAgingRequest(null, null, null, null, null, null, null, null);

        var errors = new List<ValidationError>();
        var principal = InputParser.ParseDecimal(errors, "principal", request.PrincipalTry);
        var rate = InputParser.ParseDecimal(errors, "rate", request.Rate);
        var term = LoanScheduleUseCase.ParseWholeNumber(errors, "term", request.TermMonths, 1);
        var period = LoanScheduleUseCase.ParseChoice(errors, "ratePeriod", request.RatePeriod, RatePeriod.Monthly, ("monthly", RatePeriod.Monthly), ("annual", RatePeriod.Annual));
        var method = LoanScheduleUseCase.ParseChoice(errors, "method", request.Method, RepaymentMethod.Annuity,
            ("annuity", RepaymentMethod.Annuity), ("equalPrincipal", RepaymentMethod.EqualPrincipal), ("bullet", RepaymentMethod.Bullet));
        var side = LoanScheduleUseCase.ParseChoice(errors, "side", request.Side, LoanScheduleUseCase.Lender,
            (LoanScheduleUseCase.Lender, LoanScheduleUseCase.Lender), (LoanScheduleUseCase.Borrower, LoanScheduleUseCase.Borrower));
        var planFailed = errors.Count > 0;
        var termFailed = errors.Any(e => e.Field == "term");

        var asOf = LoanScheduleUseCase.ParseWholeNumber(errors, "asOfMonth", request.AsOfMonth, 0);
        var paid = InputParser.ParseDecimal(errors, "paidTry", request.PaidTry);

        // The engine judges the fields that did parse, even when another did not (all errors at once). A field that failed to parse holds a placeholder and
        // any engine error about it is dropped. A month is judged against the term and a payment against the plan only when those were read: when they
        // were not, the upper-bound error (a value that is not negative) would be about a placeholder plan, so it is dropped too.
        var run = LoanEngine.Aging(new LoanInput(principal, rate, period, term, method), asOf, paid);
        var failed = errors.Select(e => e.Field).ToHashSet();
        var engineErrors = run.IsSuccess ? [] : run.Errors
            .Where(e => !failed.Contains(e.Field))
            .Where(e => !(termFailed && e.Field == "asOfMonth" && asOf >= 0))
            .Where(e => !(planFailed && e.Field == "paidTry" && e.Code == ValidationCodes.OutOfRange && paid >= 0m))
            .Where(e => !(planFailed && e.Field is "result"))
            .ToList();

        IReadOnlyList<ValidationError> all = [.. errors, .. engineErrors];
        return all.Count == 0
            ? Result<LoanAgingResponse>.Success(new LoanAgingResponse(DataSource.Synthetic, side, LoanScheduleUseCase.MethodName(method), asOf, run.Value!))
            : Result<LoanAgingResponse>.Failure(all);
    }
}
