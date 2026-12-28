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

    // Between two numbers, an operator alone (with spaces around it) makes the pair a computed value (spec 0022, R-3): the letters x and X
    // and these signs, and by character kind every math symbol and every dash, so the list cannot be walked around with a look-alike
    // (the fraction slash, a full-width / + * :, an em dash, an arrow, a heavy plus). The pipe is a table cell border and is not an operator.
    private static readonly char[] Operators =
    [
        '/', '*', '+', '-', 'x', 'X', ':', '^', (char)0xB7, (char)0xD7, (char)0xF7, (char)0x2013, (char)0x2212,
        (char)0xFF0F, (char)0xFF0A, (char)0xFF1A, (char)0xFF3E, (char)0xFE55, (char)0xFE61, (char)0x2715, (char)0x2716, (char)0x2795, (char)0x2796, (char)0x2797,
        // Look-alikes of x and of the division slash (review round 1, F-2): Cyrillic х and Х, full-width ｘ and Ｘ, the backslash forms, the modifier letter ˆ.
        (char)0x0445, (char)0x0425, (char)0xFF58, (char)0xFF38, (char)0x5C, (char)0xFF3C, (char)0xFE68, (char)0x02C6,
    ];

    // Compatibility look-alikes that a normalization may not fold (spelled out so that a host without full normalization still refuses them),
    // and the asterisk, asterism and star forms that are punctuation, not symbols (review round 2, #1).
    private static readonly char[] MoreOperators =
    [
        (char)0x02E3, (char)0x2093, (char)0x24CD, (char)0x24E7, (char)0x204E, (char)0x2051, (char)0x2042, (char)0x066D, (char)0x29F8, (char)0x29F9,
        // Spec 0072 (B-37): a hyphen bullet, a katakana prolonged sound mark, a double vertical line, a swung dash, an overline
        // and the Greek and Latin chi look-alikes of x (letters and punctuation, so the symbol categories do not catch them).
        (char)0x2043, (char)0x30FC, (char)0x2016, (char)0x2053, (char)0x203E, (char)0x03C7, (char)0x03A7, (char)0xAB53,
    ];

    // Box-drawing horizontals (light, heavy, dashed, double and the half lines): a table border is vertical, a horizontal can stand for a minus (spec 0072).
    private static bool IsHorizontalBoxDrawing(int value) =>
        value is 0x2500 or 0x2501 or 0x2504 or 0x2505 or 0x2508 or 0x2509 or 0x254C or 0x254D or 0x2550
            or 0x2574 or 0x2576 or 0x2578 or 0x257A or 0x257C or 0x257E;

    // A single character between two numbers is an operation when it is on the list, a math symbol, a dash, or any other symbol or modifier
    // symbol (vertical box-drawing and broken-bar table borders excepted: "│ Yıl 3 │ 820.000.000 │" is a table row). A letter or a plain
    // punctuation mark is not: "3 a 5" and "3, 5" are not operations.
    private static bool IsOperator(Rune rune)
    {
        if (rune.IsBmp && (Array.IndexOf(Operators, (char)rune.Value) >= 0 || Array.IndexOf(MoreOperators, (char)rune.Value) >= 0))
        {
            return true;
        }

        var category = Rune.GetUnicodeCategory(rune);
        if (IsHorizontalBoxDrawing(rune.Value))
        {
            return true;
        }

        if (rune.Value is '|' or 0xA6 or (>= 0x2500 and <= 0x2570) or (>= 0x2574 and <= 0x257F))
        {
            return false;
        }

        return category is UnicodeCategory.MathSymbol or UnicodeCategory.DashPunctuation
            or UnicodeCategory.OtherSymbol or UnicodeCategory.ModifierSymbol;
    }

    // An invisible math operator (function application, invisible times, separator, plus) between two digits makes them a computed value
    // (spec 0022, R-3): they are format characters and would otherwise be dropped, and "3<invisible times>4" would read as 34.
    [GeneratedRegex(@"[0-9][\s\p{Cf}]*[\u2061-\u2064][\s\p{Cf}]*[0-9]")]
    private static partial Regex InvisibleOperatorBetweenDigits();

    // The stored years (ProjectionEngine.HorizonYears): only these numbers are a year label (spec 0022, K-1).
    private static readonly string[] YearNumbers = ["1", "3", "5"];

    // Any space character (a space, a no-break, thin, figure or narrow space), an apostrophe or an underscore between digit groups
    // of three is a thousands mark.
    private static readonly char[] GroupMarks = ['\'', (char)0x2019, '_'];

    // A tab is drawn as a space and is a thousands mark like one (spec 0022, R-4); a line break is not (it starts another line).
    private static bool IsGroupMark(char c) =>
        c == '\t' || Array.IndexOf(GroupMarks, c) >= 0 || char.GetUnicodeCategory(c) == UnicodeCategory.SpaceSeparator;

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

        if (InvisibleOperatorBetweenDigits().IsMatch(text))
        {
            return false;
        }

        // A bidirectional control character changes how the digits of the answer are drawn (U+202E reverses them), so the number read here
        // is not the number on the screen: an answer with a digit and such a character is refused (spec 0024, backlog B-36).
        if (text.Any(IsAsciiDigitChar) && text.Any(IsBidiControl))
        {
            return false;
        }

        // An invisible format character (a zero-width space or joiner, a tag character outside the basic plane) is dropped: the number is
        // read as it looks. This reads whole characters (runes), as the check for a number written with another digit does.
        text = DropFormatCharacters(text);

        // A combining mark or an invisible filler against a digit changes what the number looks like and cannot be compared: refused.
        if (HasUnreadableCharacterAgainstDigit(text))
        {
            return false;
        }

        text = JoinSplitNumbers(text);

        Match? previous = null;
        foreach (Match match in Token().Matches(text))
        {
            // ".5" would be read as 5: a number that starts with a separator is not a whole number the scenario can hold.
            if (match.Index > 0 && text[match.Index - 1] is '.' or ',')
            {
                return false;
            }

            if (previous is not null)
            {
                var between = text[(previous.Index + previous.Length)..match.Index];
                if (IsOperatorOnly(between) && !IsLabelSeparator(text, previous, between))
                {
                    return false;
                }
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

    private static bool IsAsciiDigitChar(char c) => c is >= '0' and <= '9';

    // Arabic letter mark, left/right marks, embeddings and overrides, isolates.
    private static bool IsBidiControl(char c) =>
        c is (char)0x061C or (char)0x200E or (char)0x200F or (>= (char)0x202A and <= (char)0x202E) or (>= (char)0x2066 and <= (char)0x2069);

    private static string DropFormatCharacters(string text)
    {
        var kept = new StringBuilder(text.Length);
        foreach (var rune in text.EnumerateRunes())
        {
            if (Rune.GetUnicodeCategory(rune) != UnicodeCategory.Format)
            {
                kept.Append(rune.ToString());
            }
        }

        return kept.ToString();
    }

    /// <summary>
    /// A mark, a control character (not a tab or a line break), a private-use or unassigned character, a line or paragraph separator or an
    /// invisible filler changes what a number looks like and is not read: it is refused right after a digit (a mark), next to a digit (a
    /// filler) and anywhere between two digit groups (spec 0022, R-4, review round 1 F-1: "1.<mark>000" must not be read as 1 and 0).
    /// Between two words it is no concern of the number check.
    /// </summary>
    private static bool HasUnreadableCharacterAgainstDigit(string text)
    {
        var runes = text.EnumerateRunes().ToArray();
        for (var i = 0; i < runes.Length; i++)
        {
            var category = Rune.GetUnicodeCategory(runes[i]);
            var isMark = category is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark;
            var isFiller = runes[i].IsBmp && AssistantNumberWords.IsInvisibleFiller((char)runes[i].Value);
            var isOther = (category == UnicodeCategory.Control && runes[i].Value is not (9 or 10 or 13))
                          || category is UnicodeCategory.PrivateUse or UnicodeCategory.OtherNotAssigned
                              or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator;
            if (!(isMark || isFiller || isOther))
            {
                continue;
            }

            var afterDigit = i > 0 && IsAsciiDigit(runes[i - 1]);
            var beforeDigit = i + 1 < runes.Length && IsAsciiDigit(runes[i + 1]);
            if ((isMark && afterDigit) || (isFiller && (afterDigit || beforeDigit)) || (DigitBefore(runes, i) && DigitAfter(runes, i)))
            {
                return true;
            }
        }

        return false;
    }

    // The nearest letter or digit on that side, looking past spaces and punctuation, is a digit.
    private static bool DigitBefore(Rune[] runes, int index)
    {
        var j = index - 1;
        while (j >= 0 && !Rune.IsLetterOrDigit(runes[j]))
        {
            j--;
        }

        return j >= 0 && IsAsciiDigit(runes[j]);
    }

    private static bool DigitAfter(Rune[] runes, int index)
    {
        var j = index + 1;
        while (j < runes.Length && !Rune.IsLetterOrDigit(runes[j]))
        {
            j++;
        }

        return j < runes.Length && IsAsciiDigit(runes[j]);
    }

    private static bool IsAsciiDigit(Rune rune) => rune.Value is >= '0' and <= '9';

    /// <summary>
    /// A year label is a stored year number written after the word "yıl" ("Yıl 3"); the separator right after it ("Yıl 3: 820.000.000",
    /// "Yıl 3 - 820.000.000") names the year, it is not an operation (spec 0022, R-1). The number after it is still checked.
    /// </summary>
    private static bool IsLabelSeparator(string text, Match previous, string between)
    {
        var separator = between.Trim();

        // Only spaces and a tab may stand next to the separator: "Yıl 3<line break>- 820.000.000" is not a label (review round 1, F-5).
        return separator.Length == 1 && separator[0] is ':' or '-' or (char)0x2013 or (char)0x2014
            && between.All(c => c == separator[0] || c == '\t' || char.GetUnicodeCategory(c) == UnicodeCategory.SpaceSeparator)
            && Array.IndexOf(YearNumbers, previous.Value) >= 0
            && FollowsYearWord(text, previous.Index);
    }

    /// <summary>True when the number starting at <paramref name="numberIndex"/> is written after the word "yıl" and a space ("Yıl 3", "yıl 3", "YIL 3").</summary>
    private static bool FollowsYearWord(string text, int numberIndex)
    {
        var j = numberIndex - 1;
        var spaces = 0;
        while (j >= 0 && IsGroupMark(text[j]) && text[j] is not ('\'' or (char)0x2019 or '_'))
        {
            j--;
            spaces++;
        }

        return spaces > 0 && j >= 2
            && text[j] is 'l' or 'L' && text[j - 1] is 'ı' or 'I' && text[j - 2] is 'y' or 'Y'
            && (j == 2 || !char.IsLetterOrDigit(text[j - 3]));
    }

    /// <summary>"3 200" and "1'200" are one number (3200, 1200), not "3" and "200": a group mark between digits and exactly three more digits joins them. A year label is not joined ("Yıl 3 200 üye" is year 3 and 200 members).</summary>
    private static string JoinSplitNumbers(string text)
    {
        var joined = new StringBuilder(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            var isGroupMark = IsGroupMark(text[i])
                              && i > 0 && char.IsAsciiDigit(text[i - 1])
                              && IsThreeDigits(text, i + 1)
                              && !(IsYearLabelEnding(text, i - 1) && IsSpace(text[i]) && !IsZeroGroup(text, i + 1) && !IsChainedGroup(text, i + 1));
            if (!isGroupMark)
            {
                joined.Append(text[i]);
            }
        }

        return joined.ToString();
    }

    // The label is un-glued only from a group after a space character (spec R-5), not an apostrophe, an underscore or a tab.
    private static bool IsSpace(char c) => char.GetUnicodeCategory(c) == UnicodeCategory.SpaceSeparator;

    // "Yıl 1 000 000" is 1,000,000 to a reader: a zero group is not un-glued from the label (review round 1, F-3), so the number is
    // compared as written. Alone this clause fixes F-3.
    private static bool IsZeroGroup(string text, int groupStart) =>
        text[groupStart] == '0' && text[groupStart + 1] == '0' && text[groupStart + 2] == '0';

    // "Yıl 1 820 000 000" and "Yıl 1 820.000.000" are one long number too: a group that another group (space, mark or dot grouped)
    // follows is not un-glued either (A-5). Dropping only this clause, if the user wants "Yıl 1 820 000 000" read as year 1 and 820.000.000
    // again, is deleting the `IsChainedGroup` call above and this method (the zero-group clause stays); its tests then flip.
    private static bool IsChainedGroup(string text, int groupStart) =>
        groupStart + 3 < text.Length && (IsGroupMark(text[groupStart + 3]) || text[groupStart + 3] is '.' or ',') && IsThreeDigits(text, groupStart + 4);

    private static bool IsYearLabelEnding(string text, int digitIndex) =>
        text[digitIndex] is '1' or '3' or '5' && (digitIndex == 0 || !char.IsAsciiDigit(text[digitIndex - 1])) && FollowsYearWord(text, digitIndex);

    private static bool IsThreeDigits(string text, int start) =>
        start + 3 <= text.Length
        && char.IsAsciiDigit(text[start]) && char.IsAsciiDigit(text[start + 1]) && char.IsAsciiDigit(text[start + 2])
        && (start + 3 == text.Length || !char.IsAsciiDigit(text[start + 3]));

    private static bool IsSingleOperator(string text)
    {
        var runes = text.Trim().EnumerateRunes().ToArray();
        return runes.Length == 1 && IsOperator(runes[0]);
    }

    private static bool IsOperatorOnly(string between)
    {
        // The text between is read after a compatibility normalization (NFKC): the superscript x, the circled X, a mathematical x or a
        // presentation-form colon are the plain character. Text that cannot be normalized cannot be read: refused. Two characters
        // ("->", "--", "++") are not an operation here (known limit).
        string folded;
        try
        {
            folded = between.Normalize(NormalizationForm.FormKC);
        }
        catch (ArgumentException)
        {
            return true;
        }

        // An operator before the normalization stays one after it, even when it folds into something longer or into a non-operator
        // ("⩵" becomes "==", "℅" becomes "c/o"): either reading is enough (review round 3, Low-1).
        return IsSingleOperator(between) || IsSingleOperator(folded);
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
