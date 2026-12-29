using Twin.Domain;
using Twin.Simulation;

namespace Twin.Application;

/// <summary>
/// Raw prepayment input as the boundary receives it (spec 0051): the loan fields of <see cref="LoanRequest"/> plus <c>extraMonth</c> (the month the extra
/// payment is made at the end of), <c>extraTry</c> (its amount) and <c>effect</c> "shortenTerm" | "lowerInstallment", invariant-culture numeric text.
/// Spec 0083: <c>prepayments</c> carries several extra payments instead of the flat <c>extraMonth</c> and <c>extraTry</c>; sending both is refused.
/// </summary>
public sealed record LoanPrepaymentRequest(
    string? PrincipalTry,
    string? Rate,
    string? RatePeriod,
    string? TermMonths,
    string? Method,
    string? Side,
    string? ExtraMonth,
    string? ExtraTry,
    string? Effect,
    string? InterestKind = null,
    IReadOnlyList<PrepaymentItemRequest?>? Prepayments = null);

/// <summary>One extra payment of the <c>prepayments</c> list (spec 0083): the month it is made at the end of and its amount, invariant-culture numeric text.</summary>
public sealed record PrepaymentItemRequest(string? Month, string? Amount);

/// <summary>The plan after an extra payment; the side, the method and the effect are echoed (the side only labels the screen).</summary>
public sealed record LoanPrepaymentResponse(DataSource Source, string Side, string Method, string Effect, LoanPrepayment Plan);

/// <summary>Parses a prepayment request and runs <see cref="LoanEngine.Prepay"/>. Every figure comes from the engine (domain invariant).</summary>
public sealed class LoanPrepaymentUseCase
{
    public const string ShortenTerm = "shortenTerm";
    public const string LowerInstallment = "lowerInstallment";

    public Result<LoanPrepaymentResponse> Execute(LoanPrepaymentRequest? request)
    {
        request ??= new LoanPrepaymentRequest(null, null, null, null, null, null, null, null, null);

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

        if (request.Prepayments is not null)
        {
            return ExecuteList(request, new LoanInput(principal, rate, period, term, method, kind), errors, planFailed, termFailed, side);
        }

        var extraMonth = LoanScheduleUseCase.ParseWholeNumber(errors, "extraMonth", request.ExtraMonth, 1);
        var extra = InputParser.ParseDecimal(errors, "extraTry", request.ExtraTry);
        var effect = ParseEffect(errors, request.Effect);

        // The engine judges the fields that did parse, even when another did not (all errors at once). A field that failed to parse holds a placeholder and any
        // engine error about it is dropped. The month is judged against the term and the amount against the plan only when those were read: when they were not,
        // the error would be about a placeholder plan, so it is dropped too.
        var run = LoanEngine.Prepay(new LoanInput(principal, rate, period, term, method, kind), extraMonth, extra, effect);
        var failed = errors.Select(e => e.Field).ToHashSet();
        var engineErrors = run.IsSuccess ? [] : run.Errors
            .Where(e => !failed.Contains(e.Field))
            .Where(e => !(termFailed && e.Field == "extraMonth" && extraMonth >= 1))
            .Where(e => !(planFailed && e.Field == "extraTry" && e.Code == ValidationCodes.OutOfRange && extra > 0m))
            .Where(e => !(planFailed && e.Field is "result"))
            .ToList();

        IReadOnlyList<ValidationError> all = [.. errors, .. engineErrors];
        return all.Count == 0
            ? Result<LoanPrepaymentResponse>.Success(new LoanPrepaymentResponse(DataSource.Synthetic, side, LoanScheduleUseCase.MethodName(method), EffectName(effect), run.Value!))
            : Result<LoanPrepaymentResponse>.Failure(all);
    }

    /// <summary>
    /// Several extra payments (spec 0083). The list is read item by item (a field that does not parse is named by its place, <c>prepayments[1].amount</c>) and the engine
    /// judges the rest. When an item did not parse its placeholder would give the engine false grounds (an order, a closed loan), so then no engine error about the list is shown.
    /// </summary>
    private static Result<LoanPrepaymentResponse> ExecuteList(LoanPrepaymentRequest request, LoanInput loan, List<ValidationError> errors, bool planFailed, bool termFailed, string side)
    {
        var items = request.Prepayments!;

        // The flat fields and the list say the same thing twice: which one is meant is not guessed.
        if (request.ExtraMonth is not null || request.ExtraTry is not null)
        {
            errors.Add(new ValidationError("prepayments", InputErrorCodes.AmbiguousPrepayment));
        }

        var beforeItems = errors.Count;
        var extras = new List<ExtraPayment>();
        for (var i = 0; i < Math.Min(items.Count, LoanEngine.MaxExtraPayments + 1); i++)
        {
            var month = LoanScheduleUseCase.ParseWholeNumber(errors, $"prepayments[{i}].month", items[i]?.Month, 1);
            var amount = InputParser.ParseDecimal(errors, $"prepayments[{i}].amount", items[i]?.Amount);
            extras.Add(new ExtraPayment(month, amount));
        }

        var itemsFailed = errors.Count > beforeItems;
        var effect = ParseEffect(errors, request.Effect);

        // Past the limit the engine says so ("prepayments"); the list is read one item over it and no further.
        var run = LoanEngine.Prepay(loan, extras, effect);
        var failed = errors.Select(e => e.Field).ToHashSet();
        var engineErrors = run.IsSuccess ? [] : run.Errors
            .Where(e => !failed.Contains(e.Field))
            .Where(e => !(itemsFailed && e.Field.StartsWith("prepayments[", StringComparison.Ordinal)))
            .Where(e => !(termFailed && e.Field.EndsWith("].month", StringComparison.Ordinal) && extras[ItemIndex(e.Field)].Month >= 1))
            .Where(e => !(planFailed && e.Field.EndsWith("].amount", StringComparison.Ordinal) && e.Code == ValidationCodes.OutOfRange && extras[ItemIndex(e.Field)].AmountTry > 0m))
            .Where(e => !(planFailed && e.Field is "result"))
            .ToList();

        IReadOnlyList<ValidationError> all = [.. errors, .. engineErrors];
        return all.Count == 0
            ? Result<LoanPrepaymentResponse>.Success(new LoanPrepaymentResponse(DataSource.Synthetic, side, LoanScheduleUseCase.MethodName(loan.Method), EffectName(effect), run.Value!))
            : Result<LoanPrepaymentResponse>.Failure(all);
    }

    /// <summary>The place in the list an engine field such as <c>prepayments[3].month</c> names.</summary>
    private static int ItemIndex(string field)
    {
        const int start = 12; // "prepayments[".Length
        return int.Parse(field.AsSpan(start, field.IndexOf(']', StringComparison.Ordinal) - start), System.Globalization.CultureInfo.InvariantCulture);
    }

    internal static string EffectName(PrepaymentEffect effect) => effect == PrepaymentEffect.LowerInstallment ? LowerInstallment : ShortenTerm;

    private static PrepaymentEffect ParseEffect(List<ValidationError> errors, string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            errors.Add(new ValidationError("effect", InputErrorCodes.Required));
            return PrepaymentEffect.ShortenTerm;
        }

        switch (text.Trim())
        {
            case ShortenTerm:
                return PrepaymentEffect.ShortenTerm;
            case LowerInstallment:
                return PrepaymentEffect.LowerInstallment;
            default:
                errors.Add(new ValidationError("effect", ValidationCodes.UnknownEffect));
                return PrepaymentEffect.ShortenTerm;
        }
    }
}
