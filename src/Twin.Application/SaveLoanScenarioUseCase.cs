using System.Globalization;
using Twin.Domain;
using Twin.Simulation;

namespace Twin.Application;

/// <summary>
/// Saves the inputs of a loan under a name for one user (spec 0082). The input is judged by the same rules as <c>/api/loan/schedule</c>
/// (<see cref="LoanScheduleUseCase"/>), nothing of a result is stored, and a name is never overwritten. The owner is a parameter taken from the
/// session by the caller, never from the request.
/// </summary>
public sealed class SaveLoanScenarioUseCase(ILoanScenarioRepository repository, LoanScheduleUseCase schedule, TimeProvider clock)
{
    /// <summary>Records one user may hold (spec 0082, decision 5).</summary>
    public const int MaxPerUser = 50;

    public async Task<Result<LoanScenarioDetails>> ExecuteAsync(string ownerId, SaveLoanScenarioRequest request, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ownerId);
        ArgumentNullException.ThrowIfNull(request);

        var input = request.Input ?? new LoanScenarioInput(null, null, null, null, null);
        var name = ScenarioNameRules.Normalize(request.Name);
        // The side only labels the screen and a saved loan has none; the same fixed value the screen sends.
        var checkedInput = schedule.Execute(new LoanRequest(input.PrincipalTry, input.Rate, input.RatePeriod, input.TermMonths, input.Method, LoanScheduleUseCase.Lender, input.StartDate, input.InterestKind));

        var errors = new List<ValidationError>();
        errors.AddRange(name.Errors);
        errors.AddRange(checkedInput.Errors);
        if (errors.Count > 0)
        {
            return Result<LoanScenarioDetails>.Failure(errors);
        }

        var scenario = new LoanScenario(
            Guid.NewGuid(),
            ownerId,
            name.Value!,
            TruncateToMicroseconds(clock.GetUtcNow().UtcDateTime),
            DataSource.Synthetic,
            CanonicalNumber(input.PrincipalTry!),
            CanonicalNumber(input.Rate!),
            input.RatePeriod!.Trim(),
            CanonicalNumber(input.TermMonths!),
            input.Method!.Trim(),
            string.IsNullOrWhiteSpace(input.InterestKind) ? "compound" : input.InterestKind.Trim(),
            string.IsNullOrWhiteSpace(input.StartDate) ? null : input.StartDate.Trim());

        return await repository.TryAddAsync(scenario, MaxPerUser, cancellationToken) switch
        {
            LoanScenarioAddOutcome.Added => Result<LoanScenarioDetails>.Success(LoanScenarioQueries.ToDetails(scenario)),
            LoanScenarioAddOutcome.NameTaken => Result<LoanScenarioDetails>.Failure([new ValidationError("name", InputErrorCodes.NameTaken)]),
            _ => Result<LoanScenarioDetails>.Failure([new ValidationError("name", InputErrorCodes.LoanScenarioLimit)]),
        };
    }

    /// <summary>
    /// The value as invariant text without trailing zeros ("0.0300" is "0.03", "250000.00" is "250000"). The text was judged a valid number
    /// already, so only its form is settled here; the value never changes and nothing is rounded.
    /// </summary>
    internal static string CanonicalNumber(string validText)
    {
        var text = decimal.Parse(validText.Trim(), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture)
            .ToString(CultureInfo.InvariantCulture);
        return text.Contains('.') ? text.TrimEnd('0').TrimEnd('.') : text;
    }

    /// <summary>The store keeps microseconds; truncating here makes the saved record and what is read back identical.</summary>
    private static DateTime TruncateToMicroseconds(DateTime utc) =>
        new(utc.Ticks - (utc.Ticks % (TimeSpan.TicksPerMillisecond / 1000)), DateTimeKind.Utc);
}
