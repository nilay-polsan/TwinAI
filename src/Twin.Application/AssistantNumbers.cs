using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Twin.Application;

/// <summary>
/// The "no invented figure" rule (spec 0009, R-2): every number in an assistant text must equal a value the scenario itself holds.
/// Numbers are compared by value, not by spelling, so <c>820000000</c>, <c>820.000.000</c>, <c>820 000 000</c> and
/// <c>820,000,000.00</c> are one value. Every run of digits is a number, whatever stands next to it: <c>999999999TRY</c> is the number
/// 999999999, not a word. Digits joined by an operator (<c>1/3</c>, <c>3+5</c>) are a computed value and are refused.
/// </summary>
internal static partial class AssistantNumbers
{
    // A number token: digits joined by . or , and an optional exponent ("1e5" is one token that cannot be read, so it is refused).
    // A trailing separator (the dot after "3. yıl") is not part of the token. A number without an explicit sign is compared as an absolute value; an explicit sign is checked (AssistantNumberSigns).
    [GeneratedRegex(@"\d+(?:[.,]\d+)*(?:[eE][-+]?\d+)?")]
    private static partial Regex Token();

    // Between two numbers, an operator alone (with spaces around it) makes the pair a computed value: / * + - x : ^ and the
    // multiplication, division, en dash and minus signs.
    private static readonly char[] Operators = ['/', '*', '+', '-', 'x', 'X', ':', '^', (char)0xB7, (char)0xD7, (char)0xF7, (char)0x2013, (char)0x2212];

    // Any space character (a space, a no-break, thin, figure or narrow space), an apostrophe or an underscore between digit groups
    // of three is a thousands mark.
    private static readonly char[] GroupMarks = ['\'', (char)0x2019, '_'];

    private static bool IsGroupMark(char c) =>
        Array.IndexOf(GroupMarks, c) >= 0 || char.GetUnicodeCategory(c) == UnicodeCategory.SpaceSeparator;

    /// <summary>True when every number in the text equals one of the allowed values (sign ignored); false at the first one that does not.</summary>
    public static bool AllNumbersAreAllowed(string text, IReadOnlyCollection<decimal> allowed)
    {
        // A number written with a character that is not a plain digit (², ½, a circled or full-width digit) cannot be compared: refused.
        // This looks at whole characters (runes), so a digit outside the basic plane (a mathematical bold digit) is caught as well.
        if (text.EnumerateRunes().Any(r => Rune.IsNumber(r) && r.Value is not (>= '0' and <= '9')))
        {
            return false;
        }

        var absolute = allowed.Select(Math.Abs).ToHashSet();
        var signed = allowed.ToHashSet();

        // Numbers written in words are read from the text as it came (the word scan treats an invisible format character itself).
        if (!AssistantNumberWords.AreAllowed(text, absolute))
        {
            return false;
        }

        // An invisible format character (a zero-width space or joiner) is dropped: the number is read as it looks.
        text = string.Concat(text.Where(c => char.GetUnicodeCategory(c) != UnicodeCategory.Format));
        text = JoinSplitNumbers(text);

        Match? previous = null;
        foreach (Match match in Token().Matches(text))
        {
            // ".5" would be read as 5: a number that starts with a separator is not a whole number the scenario can hold.
            if (match.Index > 0 && text[match.Index - 1] is '.' or ',')
            {
                return false;
            }

            if (previous is not null && IsOperatorOnly(text[(previous.Index + previous.Length)..match.Index]))
            {
                return false;
            }

            // An explicit sign (spec 0021) has to match the sign of a held value; a number without one is compared by its absolute value.
            var sign = AssistantNumberSigns.ExplicitSign(text, match.Index);
            var held = sign == 0
                ? Readings(match.Value).Any(absolute.Contains)
                : Readings(match.Value).Any(r => AssistantNumberSigns.Holds(signed, r, sign));
            if (!held)
            {
                return false;
            }

            previous = match;
        }

        return true;
    }

    /// <summary>"3 200" and "1'200" are one number (3200, 1200), not "3" and "200": a group mark between digits and exactly three more digits joins them.</summary>
    private static string JoinSplitNumbers(string text)
    {
        var joined = new StringBuilder(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            var isGroupMark = IsGroupMark(text[i])
                              && i > 0 && char.IsAsciiDigit(text[i - 1])
                              && IsThreeDigits(text, i + 1);
            if (!isGroupMark)
            {
                joined.Append(text[i]);
            }
        }

        return joined.ToString();
    }

    private static bool IsThreeDigits(string text, int start) =>
        start + 3 <= text.Length
        && char.IsAsciiDigit(text[start]) && char.IsAsciiDigit(text[start + 1]) && char.IsAsciiDigit(text[start + 2])
        && (start + 3 == text.Length || !char.IsAsciiDigit(text[start + 3]));

    private static bool IsOperatorOnly(string between)
    {
        var trimmed = between.Trim();
        return trimmed.Length == 1 && Array.IndexOf(Operators, trimmed[0]) >= 0;
    }

    /// <summary>
    /// The values a token can mean. "1.234,5" is Turkish and "1,234.5" is the invariant spelling, so a token can have two readings.
    /// A separator followed by exactly three digits, with no thousands mark before it, is a thousands mark and nothing else
    /// ("5.000" is five thousand, never five): otherwise the year numbers 1, 3 and 5 would let "1.000", "3,000" and "5.000" through.
    /// </summary>
    private static IEnumerable<decimal> Readings(string token)
    {
        foreach (var (group, point) in new[] { (',', '.'), ('.', ',') })
        {
            var parts = token.Split(point);
            if (parts.Length > 2)
            {
                continue;
            }

            var whole = parts[0];
            var fraction = parts.Length == 2 ? parts[1] : "";
            if (fraction.Contains(group) || !IsGrouped(whole, group) || (fraction.Length == 3 && !whole.Contains(group)))
            {
                continue;
            }

            var number = whole.Replace(group.ToString(), "") + (fraction.Length > 0 ? "." + fraction : "");
            if (decimal.TryParse(number, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value))
            {
                yield return value;
            }
        }
    }

    private static bool IsGrouped(string whole, char group)
    {
        var segments = whole.Split(group);
        return segments.Length == 1 || (segments[0].Length is >= 1 and <= 3 && segments.Skip(1).All(s => s.Length == 3));
    }
}
