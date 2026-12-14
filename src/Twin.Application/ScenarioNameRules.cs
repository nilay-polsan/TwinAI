using System.Globalization;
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

        if (HasInvalidCharacters(trimmed))
        {
            return Result<string>.Failure([new ValidationError("name", InputErrorCodes.NameInvalidCharacters)]);
        }

        return HasInvisibleCharacters(trimmed)
            ? Result<string>.Failure([new ValidationError("name", InputErrorCodes.NameInvisibleCharacters)])
            : Result<string>.Success(trimmed);
    }

    /// <summary>
    /// Spec 0025: a format character (Unicode Cf: soft hyphen, zero-width space, bidi controls, BOM, tag characters) or a line/paragraph
    /// separator is invisible or reorders the text, so a name could imitate another. The joiners U+200C and U+200D stay allowed:
    /// emoji sequences and Persian/Indic text depend on them. Runs after <see cref="HasInvalidCharacters"/>, so surrogates are paired.
    /// </summary>
    private static bool HasInvisibleCharacters(string text)
    {
        for (var i = 0; i < text.Length; i++)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(text, i);
            if (char.IsHighSurrogate(text[i]))
            {
                i++;
            }

            if (category is UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator
                || (category == UnicodeCategory.Format && text[i] is not ('\u200c' or '\u200d')))
            {
                return true;
            }
        }

        return false;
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
