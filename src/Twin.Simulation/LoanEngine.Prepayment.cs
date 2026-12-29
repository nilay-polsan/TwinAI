namespace Twin.Simulation;

public static partial class LoanEngine
{
    /// <summary>Most extra payments one plan takes (spec 0083, BR-20): the longest loan has 360 months, so a yearly bonus (30) fits twice over.</summary>
    public const int MaxExtraPayments = 60;

    /// <summary>
    /// The plan after one extra payment (spec 0051, BR-13). The extra payment is made at the end of <paramref name="extraMonth"/>, after that month's
    /// instalment, and only lowers the principal; interest runs on what is left. Only <c>decimal</c>, no clock, no rounding.
    /// It is the one-payment case of <see cref="Prepay(LoanInput, IReadOnlyList{ExtraPayment}, PrepaymentEffect)"/> and gives the same figures; the errors
    /// name the fields <c>extraMonth</c> and <c>extraTry</c>.
    /// </summary>
    public static Result<LoanPrepayment> Prepay(LoanInput input, int extraMonth, decimal extraTry, PrepaymentEffect effect)
    {
        var result = Prepay(input, [new ExtraPayment(extraMonth, extraTry)], effect);
        return result.IsSuccess
            ? result
            : Result<LoanPrepayment>.Failure([.. result.Errors.Select(e => e.Field switch
            {
                "prepayments[0].month" => new ValidationError("extraMonth", e.Code),
                "prepayments[0].amount" => new ValidationError("extraTry", e.Code),
                _ => e,
            })]);
    }

    /// <summary>
    /// The plan after several extra payments (spec 0083, BR-20), applied in month order: each one is made at the end of its month on the plan the earlier
    /// ones left. The months must rise strictly and fall inside what is left of the plan; one effect holds for all. Errors name the item
    /// (<c>prepayments[1].month</c>); the shape of every payment is judged at once, the figures step by step, so the first step that does not fit is reported.
    /// </summary>
    public static Result<LoanPrepayment> Prepay(LoanInput input, IReadOnlyList<ExtraPayment> extras, PrepaymentEffect effect)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(extras);

        var errors = Validate(input);

        // Spec 0058: the extra payment is worked out on the compound plan only; a simple-interest loan is refused rather than computed with the wrong rule.
        if (Enum.IsDefined(input.Kind) && input.Kind == InterestKind.Simple)
        {
            errors.Add(new ValidationError("interestKind", ValidationCodes.UnsupportedInterestKind));
        }

        var loanIsValid = errors.Count == 0;
        var termIsValid = input.TermMonths is >= 1 and <= MaxTermMonths;

        var tooMany = extras.Count is 0 or > MaxExtraPayments;
        if (tooMany)
        {
            errors.Add(new ValidationError("prepayments", ValidationCodes.OutOfRange));
        }

        var itemErrors = false;
        for (var i = 0; i < extras.Count && !tooMany; i++)
        {
            var (month, amount) = (extras[i].Month, extras[i].AmountTry);

            // The extra payment falls after an instalment and leaves at least one month to change: 1 to term - 1, and after the one before it.
            if (month < 1 || (termIsValid && month > input.TermMonths - 1) || (i > 0 && month <= extras[i - 1].Month))
            {
                errors.Add(new ValidationError(Item(i, "month"), ValidationCodes.OutOfRange));
                itemErrors = true;
            }

            if (amount <= 0m)
            {
                errors.Add(new ValidationError(Item(i, "amount"), ValidationCodes.OutOfRange));
                itemErrors = true;
            }
            else if (Scale(amount) > MaxDecimals)
            {
                errors.Add(new ValidationError(Item(i, "amount"), ValidationCodes.TooManyDecimals));
                itemErrors = true;
            }
        }

        if (!Enum.IsDefined(effect))
        {
            errors.Add(new ValidationError("effect", ValidationCodes.UnknownEffect));
        }
        else if (effect == PrepaymentEffect.ShortenTerm && Enum.IsDefined(input.Method) && input.Method == RepaymentMethod.Bullet)
        {
            // A bullet loan has no instalment to keep: its term ends in one payment, so it can only lower what is left.
            errors.Add(new ValidationError("effect", ValidationCodes.UnsupportedEffect));
        }

        // The extra payments are judged against the plan they fall on, so only a valid loan has them.
        LoanSchedule? original = null;
        if (loanIsValid)
        {
            var planned = Schedule(input);
            if (!planned.IsSuccess)
            {
                return Result<LoanPrepayment>.Failure([.. errors, .. planned.Errors]);
            }

            original = planned.Value!;
        }

        LoanPrepayment? plan = null;
        if (original is not null && !tooMany && !itemErrors)
        {
            try
            {
                // An effect that does not exist is reported above; the figures are judged as if it were "shorten" so the amounts are still checked.
                plan = Prepaid(input, original, extras, Enum.IsDefined(effect) ? effect : PrepaymentEffect.ShortenTerm, errors);
            }
            catch (OverflowException)
            {
                return Result<LoanPrepayment>.Failure([new ValidationError("result", ValidationCodes.ResultTooLarge)]);
            }
        }

        return errors.Count > 0 ? Result<LoanPrepayment>.Failure(errors) : Result<LoanPrepayment>.Success(plan!);
    }

    private static string Item(int index, string field) => $"prepayments[{index}].{field}";

    /// <summary>
    /// Applies the extra payments one after the other. Each works on the plan so far: its month must still be inside it (a loan that ended earlier has none left
    /// to pay), its amount may exceed that month's balance by half a cent at most (the balance has up to 28 decimals and a payment at most 6, so a payment typed as the
    /// screen shows the balance can sit half a cent either side of it, as for aging, spec 0047). Returns null, with the error added, at the first one that does not fit.
    /// </summary>
    private static LoanPrepayment? Prepaid(LoanInput input, LoanSchedule original, IReadOnlyList<ExtraPayment> extras, PrepaymentEffect effect, List<ValidationError> errors)
    {
        var rate = original.MonthlyRate;
        var term = input.TermMonths;

        // The plan so far: first the original one, then what each extra payment leaves.
        var rows = original.Rows.Select(row => new PrepaymentRow(row.Month, row.InstallmentTry, row.InterestTry, row.PrincipalTry, 0m, row.RemainingTry)).ToList();

        // The share of the original plan that stays under "shorten the term": the instalment of an annuity, the principal share of an equal-principal loan.
        // With one effect for every payment the plan so far keeps exactly these (shorten) or does not use them (lower).
        var keptInstalment = input.Method == RepaymentMethod.Annuity ? original.Rows[0].InstallmentTry : 0m;
        var keptPrincipal = input.Method == RepaymentMethod.EqualPrincipal ? original.Rows[0].PrincipalTry : 0m;

        for (var i = 0; i < extras.Count; i++)
        {
            var (extraMonth, extraTry) = (extras[i].Month, extras[i].AmountTry);
            var end = rows[^1].Month;

            if (extraMonth > end - 1)
            {
                errors.Add(new ValidationError(Item(i, "month"), ValidationCodes.OutOfRange));
                return null;
            }

            var atExtra = rows[extraMonth - 1];
            if (extraTry > atExtra.RemainingTry + Tolerance)
            {
                errors.Add(new ValidationError(Item(i, "amount"), ValidationCodes.OutOfRange));
                return null;
            }

            var remainingMonths = end - extraMonth;

            // Months up to the extra payment stay as they are; the extra payment is shown on its month, the balance after it.
            rows.RemoveRange(extraMonth, rows.Count - extraMonth);

            // What is left under half a cent closes the loan, and the extra payment shown is the balance itself, so the rows add up exactly.
            var closes = atExtra.RemainingTry - extraTry < Tolerance;
            var extra = closes ? atExtra.RemainingTry : extraTry;
            var balance = atExtra.RemainingTry - extra;
            rows[extraMonth - 1] = new PrepaymentRow(atExtra.Month, atExtra.InstallmentTry, atExtra.InterestTry, atExtra.PrincipalTry, extra, balance);

            // Lowering the instalment works the rest out again on the lower balance over the months that are left.
            var newInstalment = effect == PrepaymentEffect.LowerInstallment && input.Method == RepaymentMethod.Annuity
                ? AnnuityInstalment(balance, rate, remainingMonths)
                : keptInstalment;
            var newPrincipal = effect == PrepaymentEffect.LowerInstallment ? balance / remainingMonths : keptPrincipal;

            for (var k = 1; k <= remainingMonths && balance > 0m; k++)
            {
                var interest = balance * rate;
                var last = k == remainingMonths;

                var principal = input.Method switch
                {
                    RepaymentMethod.Annuity => last || (effect == PrepaymentEffect.ShortenTerm && balance + interest <= newInstalment) ? balance : newInstalment - interest,
                    RepaymentMethod.EqualPrincipal => last || (effect == PrepaymentEffect.ShortenTerm && balance <= newPrincipal) ? balance : newPrincipal,
                    _ => last ? balance : 0m,
                };

                balance -= principal;
                rows.Add(new PrepaymentRow(extraMonth + k, interest + principal, interest, principal, 0m, balance));
            }
        }

        var totalInterest = rows.Sum(r => r.InterestTry);
        var totalPayment = rows.Sum(r => r.InstallmentTry) + rows.Sum(r => r.ExtraPaymentTry);
        return new LoanPrepayment(
            rate,
            rows,
            term - rows[^1].Month,
            original.TotalInterestTry,
            original.TotalPaymentTry,
            totalInterest,
            totalPayment,
            original.TotalInterestTry - totalInterest);
    }
}
