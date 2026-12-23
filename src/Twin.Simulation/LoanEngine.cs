namespace Twin.Simulation;

/// <summary>
/// The repayment-schedule engine of one loan (spec 0044). Same input, same output: no clock, no randomness, no I/O.
/// Only <c>decimal</c>: the annuity power is built by repeated multiplication, never <c>Math.Pow</c> (docs/conventions.md).
/// </summary>
public static partial class LoanEngine
{
    public const decimal MaxPrincipalTry = 1_000_000_000_000m;
    // The effective yearly rate (1 + r)^12 - 1 cannot overflow while this stays at most 1 (spec 0053: largest case 2^12 - 1);
    // if it is ever raised, compute the effective rate inside Schedule's OverflowException handler (it is mapped outside it).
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

    /// <summary>Days a month counts for the age of an instalment (spec 0046, BR-12): there is no calendar, so the age is the months late times 30.</summary>
    private const int DaysPerMonth = 30;

    /// <summary>
    /// Half a cent (spec 0047): the screen shows money to two decimals while the plan carries more (11 347.1515 shows as 11 347.15), so a payment typed as
    /// shown can sit half a cent either side of the plan. A shortfall below it counts as paid and an excess up to it is ignored; it also covers the ~1e-24
    /// a 28-digit decimal leaves (12 345.67 over 37 months repeats). It is the plan's shortfall that is forgiven, half a cent in all, never half a cent per instalment.
    /// </summary>
    private const decimal Tolerance = 0.005m;

    /// <summary>
    /// The age of the unpaid instalments at month <paramref name="asOfMonth"/> (spec 0046): the payments (<paramref name="paidTry"/> in all) cover the oldest
    /// instalments first; every due instalment (month up to <paramref name="asOfMonth"/>) keeps its unpaid part, aged by the months late. No rounding, no clock.
    /// With <paramref name="lateRate"/> (spec 0052, BR-14) the unpaid parts also run up simple late interest; without it the result is exactly as before.
    /// </summary>
    public static Result<LoanAging> Aging(LoanInput input, int asOfMonth, decimal paidTry, LateInterestRate? lateRate = null) => AgingCore(input, asOfMonth, paidTry, null, [], lateRate);

    /// <summary>First and last day a date may take (spec 0054, BR-16).</summary>
    public static readonly DateOnly MinDate = new(2000, 1, 1);

    public static readonly DateOnly MaxDate = new(2100, 12, 31);

    /// <summary>
    /// The due date of each instalment (spec 0054, BR-16): the k-th is the start date plus k months, counted from the start date itself (never chained, so 31 January
    /// gives 28 February and then 31 March) and clamped to the last day of a shorter month. The start date must lie in <see cref="MinDate"/>..<see cref="MaxDate"/>.
    /// A term outside 1..<see cref="MaxTermMonths"/> is the plan's own error: no dates, no error here.
    /// </summary>
    public static Result<IReadOnlyList<DateOnly>> DueDates(DateOnly startDate, int termMonths)
    {
        if (startDate < MinDate || startDate > MaxDate)
        {
            return Result<IReadOnlyList<DateOnly>>.Failure([new ValidationError("startDate", ValidationCodes.OutOfRange)]);
        }

        var dates = new List<DateOnly>();
        if (termMonths is >= 1 and <= MaxTermMonths)
        {
            for (var k = 1; k <= termMonths; k++)
            {
                dates.Add(startDate.AddMonths(k));
            }
        }

        return Result<IReadOnlyList<DateOnly>>.Success(dates);
    }

    /// <summary>
    /// The age of the unpaid instalments on <paramref name="asOfDate"/> (spec 0054, BR-16): an instalment is due when its due date (see <see cref="DueDates"/>) is on or
    /// before that day, and its age is the real number of days since. Payments, the bands and the half-cent tolerance are as for the month overload. "Today" is an
    /// input: no system clock.
    /// </summary>
    public static Result<LoanAging> Aging(LoanInput input, DateOnly startDate, DateOnly asOfDate, decimal paidTry, LateInterestRate? lateRate = null)
    {
        ArgumentNullException.ThrowIfNull(input);

        var dateErrors = new List<ValidationError>();
        var dates = DueDates(startDate, input.TermMonths);
        dateErrors.AddRange(dates.Errors);
        if (asOfDate < MinDate || asOfDate > MaxDate || asOfDate < startDate)
        {
            dateErrors.Add(new ValidationError("asOfDate", ValidationCodes.OutOfRange));
        }

        var due = dates.IsSuccess ? dates.Value! : [];
        var dueCount = dateErrors.Count == 0 ? due.Count(d => d <= asOfDate) : 0;
        return AgingCore(input, dueCount, paidTry, month => asOfDate.DayNumber - due[month - 1].DayNumber, dateErrors, lateRate);
    }

    private static Result<LoanAging> AgingCore(LoanInput input, int asOfMonth, decimal paidTry, Func<int, int>? daysLateOf, List<ValidationError> extraErrors, LateInterestRate? lateRate)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = Validate(input);
        var planIsValid = errors.Count == 0;
        errors.AddRange(extraErrors);

        // A month can only be judged against a term that is itself valid, and a payment only against a plan that exists.
        var termIsValid = input.TermMonths is >= 1 and <= MaxTermMonths;
        if (asOfMonth < 0 || (termIsValid && asOfMonth > input.TermMonths))
        {
            errors.Add(new ValidationError("asOfMonth", ValidationCodes.OutOfRange));
        }

        if (lateRate is not null)
        {
            if (lateRate.Rate is < 0m or > MaxRate)
            {
                errors.Add(new ValidationError("lateRate", ValidationCodes.OutOfRange));
            }
            else if (Scale(lateRate.Rate) > MaxDecimals)
            {
                errors.Add(new ValidationError("lateRate", ValidationCodes.TooManyDecimals));
            }

            if (!Enum.IsDefined(lateRate.Period))
            {
                errors.Add(new ValidationError("lateRatePeriod", ValidationCodes.OutOfRange));
            }
        }

        if (paidTry < 0m)
        {
            errors.Add(new ValidationError("paidTry", ValidationCodes.OutOfRange));
        }
        else if (Scale(paidTry) > MaxDecimals)
        {
            errors.Add(new ValidationError("paidTry", ValidationCodes.TooManyDecimals));
        }

        LoanSchedule? schedule = null;
        if (planIsValid)
        {
            var planned = Schedule(input);
            if (!planned.IsSuccess)
            {
                return Result<LoanAging>.Failure([.. errors, .. planned.Errors]);
            }

            schedule = planned.Value!;
            if (paidTry > schedule.TotalPaymentTry + Tolerance && !errors.Any(e => e.Field == "paidTry"))
            {
                errors.Add(new ValidationError("paidTry", ValidationCodes.OutOfRange));
            }
        }

        return errors.Count > 0 ? Result<LoanAging>.Failure(errors) : Result<LoanAging>.Success(Age(input.PrincipalTry, schedule!, asOfMonth, paidTry, daysLateOf, lateRate));
    }

    private static LoanAging Age(decimal principal, LoanSchedule schedule, int asOfMonth, decimal paidTry, Func<int, int>? daysLateOf, LateInterestRate? lateRate)
    {
        // BR-14: simple interest, no compounding. A yearly late rate is nominal, one twelfth a month (BR-11).
        decimal? monthlyLate = lateRate is null ? null : lateRate.Period == RatePeriod.Annual ? lateRate.Rate / 12m : lateRate.Rate;
        var amounts = new decimal[5];
        var interest = new decimal[5];
        var counts = new int[5];
        decimal notYetDue = 0m;
        decimal due = 0m;

        foreach (var row in schedule.Rows)
        {
            // The payments cover the oldest instalments first, so the unpaid part of an instalment is what its running total of instalments
            // exceeds the payments by (at most the instalment itself). The running total is built the way TotalPaymentTry is, so paying
            // exactly the plan leaves exactly zero: taking the payments off instalment by instalment would leave a 1e-24 residue to count.
            // The half-cent tolerance judges that running shortfall (spec 0047), so at most half a cent of the whole plan is forgiven.
            due += row.InstallmentTry;
            var shortfall = due - paidTry;
            if (shortfall < Tolerance)
            {
                continue;
            }

            var unpaid = Math.Min(row.InstallmentTry, shortfall);

            if (row.Month > asOfMonth)
            {
                notYetDue += unpaid;
                continue;
            }

            var daysLate = daysLateOf is null ? (asOfMonth - row.Month) * DaysPerMonth : daysLateOf(row.Month);
            var band = (int)BandOf(daysLate);
            amounts[band] += unpaid;
            counts[band]++;

            // Unpaid part x monthly late rate x (days late / 30); the current band is 0 days late and carries none. The half cent forgiven above never reaches here.
            if (monthlyLate is { } late)
            {
                interest[band] += unpaid * late * ((decimal)daysLate / DaysPerMonth);
            }
        }

        var buckets = Enum.GetValues<AgingBand>().Select(b => new AgingBucket(b, amounts[(int)b], counts[(int)b], monthlyLate is null ? null : interest[(int)b])).ToList();
        var remaining = asOfMonth == 0 ? principal : schedule.Rows[asOfMonth - 1].RemainingTry;
        var totalOverdue = amounts.Sum();
        if (monthlyLate is null)
        {
            return new LoanAging(buckets, totalOverdue, notYetDue, remaining);
        }

        var totalInterest = interest.Sum();
        return new LoanAging(buckets, totalOverdue, notYetDue, remaining, totalInterest, totalOverdue + totalInterest);
    }

    private static AgingBand BandOf(int daysLate) => daysLate switch
    {
        <= 0 => AgingBand.Current,
        <= 30 => AgingBand.Days1To30,
        <= 60 => AgingBand.Days31To60,
        <= 90 => AgingBand.Days61To90,
        _ => AgingBand.Over90,
    };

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

        if (!Enum.IsDefined(input.Kind))
        {
            errors.Add(new ValidationError("interestKind", ValidationCodes.OutOfRange));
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

        // Spec 0058, BR-17: simple (flat) interest is the first principal times the monthly rate every month, and an annuity is then the same flat plan as equal principal.
        var simple = input.Kind == InterestKind.Simple;

        for (var month = 1; month <= term; month++)
        {
            var interest = (simple ? input.PrincipalTry : balance) * monthlyRate;
            var last = month == term;

            // The last month repays whatever is left, so the loan ends at exactly zero whatever the division left over.
            var principal = input.Method switch
            {
                RepaymentMethod.Annuity when !simple => last ? balance : instalment - interest,
                RepaymentMethod.Annuity or RepaymentMethod.EqualPrincipal => last ? balance : equalPrincipal,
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
