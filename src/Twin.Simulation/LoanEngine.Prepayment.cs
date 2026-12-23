namespace Twin.Simulation;

public static partial class LoanEngine
{
    /// <summary>
    /// The plan after one extra payment (spec 0051, BR-13). The extra payment is made at the end of <paramref name="extraMonth"/>, after that month's
    /// instalment, and only lowers the principal; interest runs on what is left. Only <c>decimal</c>, no clock, no rounding.
    /// </summary>
    public static Result<LoanPrepayment> Prepay(LoanInput input, int extraMonth, decimal extraTry, PrepaymentEffect effect)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = Validate(input);

        // Spec 0058: the extra payment is worked out on the compound plan only; a simple-interest loan is refused rather than computed with the wrong rule.
        if (Enum.IsDefined(input.Kind) && input.Kind == InterestKind.Simple)
        {
            errors.Add(new ValidationError("interestKind", ValidationCodes.UnsupportedInterestKind));
        }

        var loanIsValid = errors.Count == 0;
        var termIsValid = input.TermMonths is >= 1 and <= MaxTermMonths;

        // The extra payment falls after an instalment and leaves at least one month to change: 1 to term - 1.
        if (extraMonth < 1 || (termIsValid && extraMonth > input.TermMonths - 1))
        {
            errors.Add(new ValidationError("extraMonth", ValidationCodes.OutOfRange));
        }

        if (extraTry <= 0m)
        {
            errors.Add(new ValidationError("extraTry", ValidationCodes.OutOfRange));
        }
        else if (Scale(extraTry) > MaxDecimals)
        {
            errors.Add(new ValidationError("extraTry", ValidationCodes.TooManyDecimals));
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

        // The extra payment is judged against the plan, so only a valid loan has one.
        LoanSchedule? original = null;
        if (loanIsValid)
        {
            var planned = Schedule(input);
            if (!planned.IsSuccess)
            {
                return Result<LoanPrepayment>.Failure([.. errors, .. planned.Errors]);
            }

            original = planned.Value!;

            // Upper bound of the extra payment: the balance at the end of that month plus half a cent (judged only against a month that exists). The balance has up to 28
            // decimals and a payment at most 6, so a payment typed as the screen shows the balance can sit half a cent either side of it (as for aging, spec 0047).
            if (!errors.Any(e => e.Field is "extraMonth" or "extraTry") && extraTry > original.Rows[extraMonth - 1].RemainingTry + Tolerance)
            {
                errors.Add(new ValidationError("extraTry", ValidationCodes.OutOfRange));
            }
        }

        if (errors.Count > 0)
        {
            return Result<LoanPrepayment>.Failure(errors);
        }

        try
        {
            return Result<LoanPrepayment>.Success(Prepaid(input, original!, extraMonth, extraTry, effect));
        }
        catch (OverflowException)
        {
            return Result<LoanPrepayment>.Failure([new ValidationError("result", ValidationCodes.ResultTooLarge)]);
        }
    }

    private static LoanPrepayment Prepaid(LoanInput input, LoanSchedule original, int extraMonth, decimal extraTry, PrepaymentEffect effect)
    {
        var rate = original.MonthlyRate;
        var term = input.TermMonths;
        var remainingMonths = term - extraMonth;

        // Months up to the extra payment are the original plan; the extra payment is shown on its month, the balance after it.
        var rows = new List<PrepaymentRow>(term);
        for (var i = 0; i < extraMonth - 1; i++)
        {
            var row = original.Rows[i];
            rows.Add(new PrepaymentRow(row.Month, row.InstallmentTry, row.InterestTry, row.PrincipalTry, 0m, row.RemainingTry));
        }

        var atExtra = original.Rows[extraMonth - 1];

        // What is left under half a cent closes the loan, and the extra payment shown is the balance itself, so the rows add up exactly.
        var closes = atExtra.RemainingTry - extraTry < Tolerance;
        var extra = closes ? atExtra.RemainingTry : extraTry;
        var balance = atExtra.RemainingTry - extra;
        rows.Add(new PrepaymentRow(atExtra.Month, atExtra.InstallmentTry, atExtra.InterestTry, atExtra.PrincipalTry, extra, balance));

        // The share of the original plan that stays under "shorten the term": the instalment of an annuity, the principal share of an equal-principal loan.
        var keptInstalment = input.Method == RepaymentMethod.Annuity ? original.Rows[0].InstallmentTry : 0m;
        var keptPrincipal = input.Method == RepaymentMethod.EqualPrincipal ? original.Rows[0].PrincipalTry : 0m;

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

        var totalInterest = rows.Sum(r => r.InterestTry);
        var totalPayment = rows.Sum(r => r.InstallmentTry) + extra;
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
