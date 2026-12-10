namespace Twin.Application;

/// <summary>
/// The explicit sign of a number in an assistant text (spec 0021, R-1 to R-3 as amended by A-3). A minus (<c>-</c> or the minus sign
/// U+2212) or a plus written directly against the first digit is a sign, unless a letter or a digit stands on its left (<c>yıl-3</c>,
/// <c>Q3-2026</c>): then it is a hyphen or an operator. Any other character on its left (a space, a colon, an equals sign, a markdown
/// asterisk or a table bar) leaves it a sign, so <c>**-50.000.000**</c> and <c>Fark:-50.000.000</c> are signed numbers. A signed number
/// has to equal a held value of that sign. A mark that is not attached to the digits (<c>- 50.000.000</c>) and an en dash are not signs:
/// the number is compared by its absolute value as before. A number without a sign keeps being compared by its absolute value too:
/// the direction of a change is said in words, and that is not checked (a known limit).
/// </summary>
internal static class AssistantNumberSigns
{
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

        return signIndex == 0 || !char.IsLetterOrDigit(text[signIndex - 1]) ? sign : 0;
    }

    /// <summary>True when a held value equals the magnitude with the given sign. Zero has no sign: any sign matches a held zero.</summary>
    public static bool Holds(IReadOnlySet<decimal> heldValues, decimal magnitude, int sign) =>
        heldValues.Contains(magnitude == 0m ? 0m : sign * magnitude);
}
