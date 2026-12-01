namespace Twin.Simulation;

/// <summary>
/// The pure calculation engine. Same input, same output: no clock, no randomness, no I/O
/// (docs/architecture.md, forbidden dependency 1). Steps monthly (BR-2); fund size is the initial fund
/// plus accumulated dues, with no returns, inflation, expenses or member changes in this model.
/// </summary>
public static class ProjectionEngine
{
    public const int MaxMemberCount = 10_000_000;
    public const decimal MinIncreaseRate = -0.50m;
    public const decimal MaxIncreaseRate = 2.00m;

    private const int MoneyDecimals = 2;
    private const int RateDecimals = 4; // a ratio with at most two decimal places as a percentage (12,50 % = 0.1250)
    private static readonly int[] HorizonYears = [1, 3, 5];

    public static Result<Projection> Run(SimulationInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = Validate(input);
        if (errors.Count > 0)
        {
            return Result<Projection>.Failure(errors);
        }

        try
        {
            return Result<Projection>.Success(Calculate(input));
        }
        catch (OverflowException)
        {
            // The input is valid on its own but the accumulated figure does not fit a decimal.
            return Result<Projection>.Failure([new ValidationError("result", ValidationCodes.ResultTooLarge)]);
        }
    }

    private static List<ValidationError> Validate(SimulationInput input)
    {
        var errors = new List<ValidationError>();

        CheckMoney(errors, "initialFund", input.InitialFundTry);
        CheckMoney(errors, "monthlyDues", input.MonthlyDuesTry);

        if (input.MemberCount is < 0 or > MaxMemberCount)
        {
            errors.Add(new ValidationError("memberCount", ValidationCodes.OutOfRange));
        }

        if (input.DuesIncreaseRate is < MinIncreaseRate or > MaxIncreaseRate)
        {
            errors.Add(new ValidationError("duesIncreaseRate", ValidationCodes.OutOfRange));
        }
        else if (decimal.Round(input.DuesIncreaseRate, RateDecimals) != input.DuesIncreaseRate)
        {
            errors.Add(new ValidationError("duesIncreaseRate", ValidationCodes.TooManyDecimals));
        }

        return errors;
    }

    private static void CheckMoney(List<ValidationError> errors, string field, decimal value)
    {
        if (value < 0m)
        {
            errors.Add(new ValidationError(field, ValidationCodes.OutOfRange));
        }
        else if (decimal.Round(value, MoneyDecimals) != value)
        {
            errors.Add(new ValidationError(field, ValidationCodes.TooManyDecimals));
        }
    }

    private static Projection Calculate(SimulationInput input)
    {
        var baseMonthly = input.MemberCount * input.MonthlyDuesTry;
        var scenarioMonthly = input.MemberCount * (input.MonthlyDuesTry * (1m + input.DuesIncreaseRate));

        var baseFund = input.InitialFundTry;
        var scenarioFund = input.InitialFundTry;
        var points = new List<ProjectionPoint>(HorizonYears.Length);
        var lastMonth = HorizonYears[^1] * 12;

        for (var month = 1; month <= lastMonth; month++)
        {
            baseFund += baseMonthly;
            scenarioFund += scenarioMonthly;

            if (month % 12 == 0 && Array.IndexOf(HorizonYears, month / 12) >= 0)
            {
                points.Add(new ProjectionPoint(month / 12, baseFund, scenarioFund, scenarioFund - baseFund));
            }
        }

        return new Projection(points);
    }
}
