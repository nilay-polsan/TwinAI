namespace Twin.Application;

/// <summary>
/// The explicit sign of a number in an assistant text (spec 0021, R-1 to R-3). A minus (<c>-</c> or the minus sign U+2212) or a plus
/// written directly against the first digit, with a space, the start of the text or an opening bracket or quote on its left, says the
/// number is negative or positive; it then has to equal a held value of that sign. Any other mark is not a sign (<c>yıl-3</c>,
/// <c>- 50.000.000</c>, an en dash) and the number is compared by its absolute value as before. A number without a sign keeps being
/// compared by its absolute value too: the direction of a change is said in words, and that is not checked (a known limit).
/// </summary>
internal static class AssistantNumberSigns
{
    // What may stand to the left of a sign besides white space: an opening bracket or quote.
    private static readonly char[] OpeningMarks = ['(', '[', '"', '\'', (char)0x201C, (char)0x2018, (char)0x201E];

    private const char MinusSign = (char)0x2212;

    /// <summary>-1 for an explicit minus, +1 for an explicit plus, 0 when the number at <paramref name="numberIndex"/> carries no sign.</summary>
    public static int ExplicitSign(string text, int numberIndex)
    {
        var signIndex = numberIndex - 1;
        if (signIndex < 0)
        {
            return 0;
        }

        var sign = text[signIndex] switch
        {
            '-' or MinusSign => -1,
            '+' => 1,
            _ => 0,
        };
        if (sign == 0)
        {
            return 0;
        }

        return signIndex == 0 || char.IsWhiteSpace(text[signIndex - 1]) || Array.IndexOf(OpeningMarks, text[signIndex - 1]) >= 0
            ? sign
            : 0;
    }

    /// <summary>True when a held value equals the magnitude with the given sign. Zero has no sign: any sign matches a held zero.</summary>
    public static bool Holds(IReadOnlySet<decimal> heldValues, decimal magnitude, int sign) =>
        heldValues.Contains(magnitude == 0m ? 0m : sign * magnitude);
}
