using Twin.Domain;
using Twin.Simulation;

namespace Twin.Application;

/// <summary>
/// Raw aging input as the boundary receives it (spec 0046): the loan fields of <see cref="LoanRequest"/> plus <c>asOfMonth</c> (the month "today" is the end of,
/// 0 to the term) and <c>paidTry</c> (everything paid so far), invariant-culture numeric text. <c>lateRate</c> and <c>lateRatePeriod</c> (spec 0052) are optional,
/// both or neither: with them the age bands also carry the late interest.
/// </summary>
public sealed record LoanAgingRequest(
    string? PrincipalTry,
    string? Rate,
    string? RatePeriod,
    string? TermMonths,
    string? Method,
    string? Side,
    string? AsOfMonth,
    string? PaidTry,
    string? LateRate = null,
    string? LateRatePeriod = null,
    string? StartDate = null,
    string? AsOfDate = null,
    string? InterestKind = null);

/// <summary>
/// The age bands of a loan at a month; the side and the method are echoed (the side only labels the screen). With dates (spec 0054) <see cref="AsOfMonth"/> is the number of
/// instalments due on <see cref="AsOfDate"/>, which is echoed; without them <see cref="AsOfDate"/> is null.
/// </summary>
public sealed record LoanAgingResponse(DataSource Source, string Side, string Method, int AsOfMonth, LoanAging Aging, DateOnly? AsOfDate = null);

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
        var kind = LoanScheduleUseCase.ParseInterestKind(errors, request.InterestKind);
        var planFailed = errors.Count > 0;
        var termFailed = errors.Any(e => e.Field == "term");

        // Spec 0054: dates replace the month, both together or none. Whitespace is no date; a date that is present but wrong is invalid, not missing.
        var startGiven = !string.IsNullOrWhiteSpace(request.StartDate);
        var asOfDateGiven = !string.IsNullOrWhiteSpace(request.AsOfDate);
        var useDates = startGiven || asOfDateGiven;
        DateOnly? startDate = null;
        DateOnly? asOfDate = null;
        var asOf = 0;
        if (useDates)
        {
            startDate = LoanScheduleUseCase.ParseDate(errors, "startDate", request.StartDate);
            asOfDate = LoanScheduleUseCase.ParseDate(errors, "asOfDate", request.AsOfDate);
            if (!startGiven)
            {
                errors.Add(new ValidationError("startDate", InputErrorCodes.IncompleteDates));
            }

            if (!asOfDateGiven)
            {
                errors.Add(new ValidationError("asOfDate", InputErrorCodes.IncompleteDates));
            }

            // The engine judges the range of two dates that both parsed; a lone date is judged here so its range error comes with the incomplete one.
            if (startDate is null != asOfDate is null)
            {
                foreach (var (field, date) in new[] { ("startDate", startDate), ("asOfDate", asOfDate) })
                {
                    if (date is { } d && (d < LoanEngine.MinDate || d > LoanEngine.MaxDate))
                    {
                        errors.Add(new ValidationError(field, ValidationCodes.OutOfRange));
                    }
                }
            }

            if (startGiven && asOfDateGiven && !string.IsNullOrWhiteSpace(request.AsOfMonth))
            {
                errors.Add(new ValidationError("asOfMonth", InputErrorCodes.ConflictingAsOf));
            }
        }
        else
        {
            asOf = LoanScheduleUseCase.ParseWholeNumber(errors, "asOfMonth", request.AsOfMonth, 0);
        }

        var paid = InputParser.ParseDecimal(errors, "paidTry", request.PaidTry);
        var lateRate = ParseLateRate(errors, request.LateRate, request.LateRatePeriod);

        // The engine judges the fields that did parse, even when another did not (all errors at once). A field that failed to parse holds a placeholder and
        // any engine error about it is dropped. A month is judged against the term and a payment against the plan only when those were read: when they
        // were not, the upper-bound error (a value that is not negative) would be about a placeholder plan, so it is dropped too.
        var loan = new LoanInput(principal, rate, period, term, method, kind);
        var dated = startDate is not null && asOfDate is not null;
        var run = dated ? LoanEngine.Aging(loan, startDate!.Value, asOfDate!.Value, paid, lateRate) : LoanEngine.Aging(loan, asOf, paid, lateRate);
        var failed = errors.Select(e => e.Field).ToHashSet();
        var engineErrors = run.IsSuccess ? [] : run.Errors
            .Where(e => !failed.Contains(e.Field))
            .Where(e => !(termFailed && e.Field == "asOfMonth" && asOf >= 0))
            .Where(e => !(planFailed && e.Field == "paidTry" && e.Code == ValidationCodes.OutOfRange && paid >= 0m))
            .Where(e => !(planFailed && e.Field is "result"))
            .ToList();

        IReadOnlyList<ValidationError> all = [.. errors, .. engineErrors];
        if (all.Count > 0)
        {
            return Result<LoanAgingResponse>.Failure(all);
        }

        // With dates the month shown is how many instalments were due that day (a count of dates, no arithmetic on them).
        var dueCount = dated ? LoanEngine.DueDates(startDate!.Value, term).Value!.Count(d => d <= asOfDate!.Value) : asOf;
        return Result<LoanAgingResponse>.Success(new LoanAgingResponse(DataSource.Synthetic, side, LoanScheduleUseCase.MethodName(method), dueCount, run.Value!, dated ? asOfDate : null));
    }

    /// <summary>
    /// The optional late rate (spec 0052, CB-4): neither field is no late interest; one without the other is refused on the field that is missing; a value that is
    /// there is read and judged by the engine, so every error comes back at once.
    /// </summary>
    private static LateInterestRate? ParseLateRate(List<ValidationError> errors, string? rateText, string? periodText)
    {
        var hasRate = !string.IsNullOrWhiteSpace(rateText);
        var hasPeriod = !string.IsNullOrWhiteSpace(periodText);
        if (!hasRate && !hasPeriod)
        {
            return null;
        }

        var rate = hasRate ? InputParser.ParseDecimal(errors, "lateRate", rateText) : 0m;
        var period = hasPeriod
            ? LoanScheduleUseCase.ParseChoice(errors, "lateRatePeriod", periodText, RatePeriod.Monthly, ("monthly", RatePeriod.Monthly), ("annual", RatePeriod.Annual))
            : RatePeriod.Monthly;
        if (!hasRate)
        {
            errors.Add(new ValidationError("lateRate", InputErrorCodes.IncompleteLateRate));
        }

        if (!hasPeriod)
        {
            errors.Add(new ValidationError("lateRatePeriod", InputErrorCodes.IncompleteLateRate));
        }

        return new LateInterestRate(rate, period);
    }
}
