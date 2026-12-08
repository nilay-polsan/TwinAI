using System.Globalization;
using System.Text.RegularExpressions;

namespace Twin.Application;

/// <summary>
/// The "no invented figure" rule (spec 0009, R-2): every number in an assistant text must equal a value the scenario itself holds.
/// Numbers are compared by value, not by spelling, so <c>820000000</c>, <c>820.000.000</c> and <c>820,000,000.00</c> are one value.
/// </summary>
internal static partial class AssistantNumbers
{
    // A number token: digits joined by . or , with an optional sign, standing alone: Q3 or 2026a are words, not numbers.
    // A trailing separator (the dot after "3. yıl") is not part of the token.
    [GeneratedRegex(@"(?<![\p{L}\p{N}_])[-+−]?\d+(?:[.,]\d+)*(?![\p{L}\p{N}_])")]
    private static partial Regex Token();

    /// <summary>True when every number token in the text equals one of the allowed values (sign ignored).</summary>
    public static bool AllNumbersAreAllowed(string text, IReadOnlyCollection<decimal> allowed)
    {
        var absolute = allowed.Select(Math.Abs).ToHashSet();
        foreach (Match match in Token().Matches(text))
        {
            var digits = match.Value.TrimStart('-', '+', (char)0x2212);
            if (!Readings(digits).Any(absolute.Contains))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// The values a token can mean. "1.000" is one thousand in Turkish and one in the invariant spelling, so a token can have two;
    /// a separator only counts as a thousands mark when exactly three digits follow it.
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
            if (fraction.Contains(group) || !IsGrouped(whole, group))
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
