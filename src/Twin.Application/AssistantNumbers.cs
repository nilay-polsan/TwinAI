using System.Globalization;
using System.Text.RegularExpressions;

namespace Twin.Application;

/// <summary>
/// The "no invented figure" rule (spec 0009, R-2): every number in an assistant text must equal a value the scenario itself holds.
/// Numbers are compared by value, not by spelling, so <c>820000000</c>, <c>820.000.000</c> and <c>820,000,000.00</c> are one value.
/// Every run of digits is a number, whatever stands next to it: <c>999999999TRY</c> is the number 999999999, not a word.
/// </summary>
internal static partial class AssistantNumbers
{
    // A number token: digits joined by . or , and an optional exponent ("1e5" is one token that cannot be read, so it is refused).
    // A trailing separator (the dot after "3. yıl") is not part of the token. The sign is ignored: the values are compared as absolute values.
    [GeneratedRegex(@"\d+(?:[.,]\d+)*(?:[eE][-+]?\d+)?")]
    private static partial Regex Token();

    /// <summary>True when every number in the text equals one of the allowed values (sign ignored); false at the first one that does not.</summary>
    public static bool AllNumbersAreAllowed(string text, IReadOnlyCollection<decimal> allowed)
    {
        // A number written with a character that is not a plain digit (², ½, a circled or full-width digit) cannot be compared: refused.
        if (text.Any(c => char.IsNumber(c) && c is not (>= '0' and <= '9')))
        {
            return false;
        }

        var absolute = allowed.Select(Math.Abs).ToHashSet();
        foreach (Match match in Token().Matches(text))
        {
            if (!Readings(match.Value).Any(absolute.Contains))
            {
                return false;
            }
        }

        return true;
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
