using Twin.Domain;

namespace Twin.Application;

/// <summary>
/// Raw user input as the boundary receives it: invariant-culture numeric text ("1000.50"), the rate as a
/// ratio ("0.2000" for 20 %). Parsing and validation happen here and in the engine, never in the client.
/// </summary>
public sealed record SimulationRequest(string? InitialFundTry, string? MemberCount, string? MonthlyDuesTry, string? DuesIncreaseRate);

public sealed record PointResult(int Years, decimal BaseFundSizeTry, decimal ScenarioFundSizeTry, decimal DifferenceTry);

/// <summary>A computed projection; <see cref="Source"/> says where the data comes from (BR-7).</summary>
public sealed record SimulationResponse(DataSource Source, IReadOnlyList<PointResult> Points);

public sealed record SaveScenarioRequest(string? Name, SimulationRequest Input);

public sealed record ScenarioDetails(
    Guid Id,
    string Name,
    DateTime CreatedUtc,
    DataSource Source,
    decimal InitialFundTry,
    int MemberCount,
    decimal MonthlyDuesTry,
    decimal DuesIncreaseRate,
    IReadOnlyList<PointResult> Points);

/// <summary>Error codes raised by the application layer (the engine has its own, <c>ValidationCodes</c>).</summary>
public static class InputErrorCodes
{
    public const string Required = "required";
    public const string NotANumber = "notANumber";
    public const string NotAnInteger = "notAnInteger";
    public const string InvalidDate = "invalidDate";
    public const string IncompleteDates = "incompleteDates";
    public const string ConflictingAsOf = "conflictingAsOf";
    public const string TooManyDigits = "tooManyDigits";
    public const string NameRequired = "nameRequired";
    public const string NameTooLong = "nameTooLong";
    public const string NameInvalidCharacters = "nameInvalidCharacters";
    public const string NameInvisibleCharacters = "nameInvisibleCharacters";
    public const string NameTaken = "nameTaken";
    public const string NotFound = "notFound";
    public const string ComparisonTooFew = "comparisonTooFew";
    public const string ComparisonTooMany = "comparisonTooMany";
    public const string ComparisonDuplicate = "comparisonDuplicate";
    public const string ComparisonInvalidId = "comparisonInvalidId";
    public const string ReferenceNotSelected = "referenceNotSelected";
    public const string QuestionTooLong = "questionTooLong";
    public const string AssistantRealData = "assistantRealData";
    public const string AssistantUnavailable = "assistantUnavailable";
    public const string IncompleteLateRate = "incompleteLateRate";
    public const string InvalidInterestKind = "invalidInterestKind";
    public const string LoanScenarioLimit = "loanScenarioLimit";
    public const string AmbiguousPrepayment = "ambiguousPrepayment";
}
