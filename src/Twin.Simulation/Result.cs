namespace Twin.Simulation;

/// <summary>A rejected input value: which field, and a stable machine-readable code (never prose).</summary>
public sealed record ValidationError(string Field, string Code);

/// <summary>Stable codes of <see cref="ValidationError"/>; the presentation layer turns them into Turkish messages.</summary>
public static class ValidationCodes
{
    public const string OutOfRange = "outOfRange";
    public const string TooManyDecimals = "tooManyDecimals";
    public const string ResultTooLarge = "resultTooLarge";
    public const string UnknownEffect = "unknownEffect";
    public const string UnsupportedEffect = "unsupportedEffect";
    public const string UnsupportedInterestKind = "unsupportedInterestKind";
}

/// <summary>
/// Outcome of an operation that can fail on expected grounds (invalid input). Exceptions are reserved
/// for programming errors (docs/conventions.md, Error handling).
/// </summary>
public sealed class Result<T>
{
    private Result(T? value, IReadOnlyList<ValidationError> errors)
    {
        Value = value;
        Errors = errors;
    }

    public bool IsSuccess => Errors.Count == 0;

    public T? Value { get; }

    public IReadOnlyList<ValidationError> Errors { get; }

    public static Result<T> Success(T value) => new(value, []);

    public static Result<T> Failure(IReadOnlyList<ValidationError> errors) => new(default, errors);
}
