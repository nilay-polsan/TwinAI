using Twin.Simulation;

namespace Twin.Application;

internal static class ScenarioNameRules
{
    public const int MaxLength = 100;

    /// <summary>Trims the name and checks 1-100 characters. Uniqueness is the repository's job.</summary>
    public static Result<string> Normalize(string? name)
    {
        var trimmed = name?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return Result<string>.Failure([new ValidationError("name", InputErrorCodes.NameRequired)]);
        }

        return trimmed.Length > MaxLength
            ? Result<string>.Failure([new ValidationError("name", InputErrorCodes.NameTooLong)])
            : Result<string>.Success(trimmed);
    }
}
