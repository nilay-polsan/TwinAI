namespace Twin.Simulation;

/// <summary>
/// The repayment-schedule engine of one loan (spec 0044). Same input, same output: no clock, no randomness, no I/O.
/// Only <c>decimal</c>: the annuity power is built by repeated multiplication, never <c>Math.Pow</c> (docs/conventions.md).
/// </summary>
public static class LoanEngine
{
    public const decimal MaxPrincipalTry = 1_000_000_000_000m;
    public const decimal MaxRate = 1m;
    public const int MaxTermMonths = 360;

    private const int MaxDecimals = 6;

    public static Result<LoanSchedule> Schedule(LoanInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = Validate(input);
        if (errors.Count > 0)
        {
            return Result<LoanSchedule>.Failure(errors);
        }

        try
        {
            return Result<LoanSchedule>.Success(Calculate(input));
        }
        catch (OverflowException)
        {
            // The input is valid on its own but the figures do not fit a decimal (a high rate over a long term).
            return Result<LoanSchedule>.Failure([new ValidationError("result", ValidationCodes.ResultTooLarge)]);
        }
    }

    private static List<ValidationError> Validate(LoanInput input)
    {
        var errors = new List<ValidationError>();

        if (input.PrincipalTry <= 0m || input.PrincipalTry > MaxPrincipalTry)
        {
            errors.Add(new ValidationError("principal", ValidationCodes.OutOfRange));
        }
        else if (Scale(input.PrincipalTry) > MaxDecimals)
        {
            errors.Add(new ValidationError("principal", ValidationCodes.TooManyDecimals));
        }

        if (input.Rate is < 0m or > MaxRate)
        {
            errors.Add(new ValidationError("rate", ValidationCodes.OutOfRange));
        }
        else if (Scale(input.Rate) > MaxDecimals)
        {
            errors.Add(new ValidationError("rate", ValidationCodes.TooManyDecimals));
        }

        if (!Enum.IsDefined(input.RatePeriod))
        {
            errors.Add(new ValidationError("ratePeriod", ValidationCodes.OutOfRange));
        }

        if (input.TermMonths is < 1 or > MaxTermMonths)
        {
            errors.Add(new ValidationError("term", ValidationCodes.OutOfRange));
        }

        if (!Enum.IsDefined(input.Method))
        {
            errors.Add(new ValidationError("method", ValidationCodes.OutOfRange));
        }

        return errors;
    }

    /// <summary>Decimal places the value carries, trailing zeros included (a typed "0.1000000" is judged as typed, not as 0.1).</summary>
    private static int Scale(decimal value) => (decimal.GetBits(value)[3] >> 16) & 0xFF;

    private static LoanSchedule Calculate(LoanInput input)
    {
        var monthlyRate = input.RatePeriod == RatePeriod.Annual ? input.Rate / 12m : input.Rate;
        var term = input.TermMonths;
        var instalment = input.Method == RepaymentMethod.Annuity ? AnnuityInstalment(input.PrincipalTry, monthlyRate, term) : 0m;
        var equalPrincipal = input.PrincipalTry / term;

        var rows = new List<LoanRow>(term);
        var balance = input.PrincipalTry;
        decimal totalInterest = 0m;
        decimal totalPayment = 0m;

        for (var month = 1; month <= term; month++)
        {
            var interest = balance * monthlyRate;
            var last = month == term;

            // The last month repays whatever is left, so the loan ends at exactly zero whatever the division left over.
            var principal = input.Method switch
            {
                RepaymentMethod.Annuity => last ? balance : instalment - interest,
                RepaymentMethod.EqualPrincipal => last ? balance : equalPrincipal,
                _ => last ? balance : 0m,
            };

            var payment = interest + principal;
            balance -= principal;
            rows.Add(new LoanRow(month, payment, interest, principal, balance));
            totalInterest += interest;
            totalPayment += payment;
        }

        return new LoanSchedule(monthlyRate, rows, totalInterest, totalPayment);
    }

    /// <summary>P x r x (1+r)^n / ((1+r)^n - 1); with no interest the principal over the term.</summary>
    private static decimal AnnuityInstalment(decimal principal, decimal monthlyRate, int term)
    {
        if (monthlyRate == 0m)
        {
            return principal / term;
        }

        var growth = 1m;
        for (var i = 0; i < term; i++)
        {
            growth *= 1m + monthlyRate;
        }

        return principal * monthlyRate * growth / (growth - 1m);
    }
}
