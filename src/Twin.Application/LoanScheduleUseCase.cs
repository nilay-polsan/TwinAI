using System.Globalization;
using Twin.Domain;
using Twin.Simulation;

namespace Twin.Application;

/// <summary>Parses a loan request and runs <see cref="LoanEngine"/>. Every figure comes from the engine (domain invariant).</summary>
public sealed class LoanScheduleUseCase
{
    public const string Lender = "lender";
    public const string Borrower = "borrower";

    public Result<LoanScheduleResponse> Execute(LoanRequest? request)
    {
        request ??= new LoanRequest(null, null, null, null, null, null);

        var errors = new List<ValidationError>();
        var principal = InputParser.ParseDecimal(errors, "principal", request.PrincipalTry);
        var rate = InputParser.ParseDecimal(errors, "rate", request.Rate);
        var term = ParseWholeNumber(errors, "term", request.TermMonths, 1);
        var period = ParseChoice(errors, "ratePeriod", request.RatePeriod, RatePeriod.Monthly, ("monthly", RatePeriod.Monthly), ("annual", RatePeriod.Annual));
        var method = ParseChoice(errors, "method", request.Method, RepaymentMethod.Annuity,
            ("annuity", RepaymentMethod.Annuity), ("equalPrincipal", RepaymentMethod.EqualPrincipal), ("bullet", RepaymentMethod.Bullet));
        var side = ParseChoice(errors, "side", request.Side, Lender, (Lender, Lender), (Borrower, Borrower));
        var startDate = ParseDate(errors, "startDate", request.StartDate);
        var kind = ParseInterestKind(errors, request.InterestKind);

        // The engine judges the fields that did parse, even when another did not (all errors at once). A field that failed to
        // parse holds a placeholder inside its allowed range, and any engine error about it is dropped.
        var run = LoanEngine.Schedule(new LoanInput(principal, rate, period, term, method, kind));
        var failed = errors.Select(e => e.Field).ToHashSet();
        var engineErrors = run.IsSuccess ? [] : run.Errors.Where(e => !failed.Contains(e.Field)).ToList();

        // Spec 0054: a start date adds a due date to every row; without one the response is exactly what it was.
        IReadOnlyList<DateOnly>? dueDates = null;
        var dateErrors = new List<ValidationError>();
        if (startDate is { } start)
        {
            var dates = LoanEngine.DueDates(start, term);
            if (dates.IsSuccess)
            {
                dueDates = dates.Value;
            }
            else
            {
                dateErrors.AddRange(dates.Errors);
            }
        }

        IReadOnlyList<ValidationError> all = [.. errors, .. engineErrors, .. dateErrors];
        return all.Count == 0
            ? Result<LoanScheduleResponse>.Success(new LoanScheduleResponse(DataSource.Synthetic, side, MethodName(method), run.Value!, dueDates, kind))
            : Result<LoanScheduleResponse>.Failure(all);
    }

    /// <summary>The optional interest kind (spec 0058): left out or blank it is compound; "compound" and "simple" are read exactly; anything else is refused on <c>interestKind</c>.</summary>
    internal static InterestKind ParseInterestKind(List<ValidationError> errors, string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return InterestKind.Compound;
        }

        switch (text.Trim())
        {
            case "compound":
                return InterestKind.Compound;
            case "simple":
                return InterestKind.Simple;
            default:
                errors.Add(new ValidationError("interestKind", InputErrorCodes.InvalidInterestKind));
                return InterestKind.Compound;
        }
    }

    /// <summary>An optional date "yyyy-MM-dd" (spec 0054): an empty text is no date, anything else must be that exact calendar date. Invariant culture, no clock.</summary>
    internal static DateOnly? ParseDate(List<ValidationError> errors, string field, string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var trimmed = text.Trim();
        if (trimmed.Length != 10 || !DateOnly.TryParseExact(trimmed, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            errors.Add(new ValidationError(field, InputErrorCodes.InvalidDate));
            return null;
        }

        return date;
    }

    internal static string MethodName(RepaymentMethod method) => method switch
    {
        RepaymentMethod.EqualPrincipal => "equalPrincipal",
        RepaymentMethod.Bullet => "bullet",
        _ => "annuity",
    };

    /// <summary>A whole number of months; a fraction ("12.0") is refused like a member count, a value beyond the int range is clamped so the engine rejects it as out of range.</summary>
    internal static int ParseWholeNumber(List<ValidationError> errors, string field, string? text, int placeholder)
    {
        var before = errors.Count;
        var value = InputParser.ParseDecimal(errors, field, text);
        if (errors.Count > before)
        {
            return placeholder;
        }

        if ((decimal.GetBits(value)[3] >> 16 & 0xFF) != 0)
        {
            errors.Add(new ValidationError(field, InputErrorCodes.NotAnInteger));
            return placeholder;
        }

        return value > int.MaxValue ? int.MaxValue : value < int.MinValue ? int.MinValue : (int)value;
    }

    internal static T ParseChoice<T>(List<ValidationError> errors, string field, string? text, T placeholder, params (string Name, T Value)[] choices)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            errors.Add(new ValidationError(field, InputErrorCodes.Required));
            return placeholder;
        }

        foreach (var (name, value) in choices)
        {
            if (string.Equals(name, text.Trim(), StringComparison.Ordinal))
            {
                return value;
            }
        }

        errors.Add(new ValidationError(field, ValidationCodes.OutOfRange));
        return placeholder;
    }
}
