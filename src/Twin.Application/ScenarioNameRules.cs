using Twin.Simulation;

namespace Twin.Application;

internal static class ScenarioNameRules
{
    public const int MaxLength = 100;

    /// <summary>
    /// Trims the name and checks it: 1-100 characters and no control character or unpaired surrogate inside (spec 0019;
    /// a name is one line and the store cannot hold NUL). One name error, in this order: required, too long, invalid characters.
    /// Uniqueness is the repository's job.
    /// </summary>
    public static Result<string> Normalize(string? name)
    {
        var trimmed = name?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return Result<string>.Failure([new ValidationError("name", InputErrorCodes.NameRequired)]);
        }

        if (trimmed.Length > MaxLength)
        {
            return Result<string>.Failure([new ValidationError("name", InputErrorCodes.NameTooLong)]);
        }

        return HasInvalidCharacters(trimmed)
            ? Result<string>.Failure([new ValidationError("name", InputErrorCodes.NameInvalidCharacters)])
            : Result<string>.Success(trimmed);
    }

    private static bool HasInvalidCharacters(string text)
    {
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (char.IsControl(c))
            {
                return true;
            }

            if (char.IsHighSurrogate(c) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
            {
                i++;
            }
            else if (char.IsSurrogate(c))
            {
                return true;
            }
        }

        return false;
    }
}
