using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Twin.Application;

/// <summary>
/// Numbers written in words (spec 0021, R-4 to R-7): "yüz milyon" or "sekiz yüz yirmi milyon" is read as a value, which has to equal a
/// held value. A run of number words is checked when it holds a magnitude word (yüz, bin, milyon, milyar, trilyon, also with a case
/// ending such as "milyonu" or "milyonluk") or two or more number words. A single small word ("bir", "altı", "yedi") is not checked: "bir" is
/// in every sentence and "altı" and "yedi" have other meanings (a known limit). A run that cannot be read as one number ("iki üç ay")
/// is not a number and is ignored unless it holds a magnitude word, then it is refused. A digit number followed by a magnitude word
/// ("820 milyon") is not read here: the digits are compared on their own, as before.
/// </summary>
internal static partial class AssistantNumberWords
{
    [GeneratedRegex(@"\p{L}+")]
    private static partial Regex WordToken();

    private enum Kind
    {
        Unit,
        Tens,
        Hundred,
        Scale,
    }

    private readonly record struct NumberWord(Kind Kind, long Value);

    private static readonly Dictionary<string, NumberWord> Words = new Dictionary<string, NumberWord>()
    {
        ["sıfır"] = new(Kind.Unit, 0),
        ["bir"] = new(Kind.Unit, 1),
        ["iki"] = new(Kind.Unit, 2),
        ["üç"] = new(Kind.Unit, 3),
        ["dört"] = new(Kind.Unit, 4),
        ["beş"] = new(Kind.Unit, 5),
        ["altı"] = new(Kind.Unit, 6),
        ["yedi"] = new(Kind.Unit, 7),
        ["sekiz"] = new(Kind.Unit, 8),
        ["dokuz"] = new(Kind.Unit, 9),
        ["on"] = new(Kind.Tens, 10),
        ["yirmi"] = new(Kind.Tens, 20),
        ["otuz"] = new(Kind.Tens, 30),
        ["kırk"] = new(Kind.Tens, 40),
        ["elli"] = new(Kind.Tens, 50),
        ["altmış"] = new(Kind.Tens, 60),
        ["yetmiş"] = new(Kind.Tens, 70),
        ["seksen"] = new(Kind.Tens, 80),
        ["doksan"] = new(Kind.Tens, 90),
        ["yüz"] = new(Kind.Hundred, 100),
        ["bin"] = new(Kind.Scale, 1_000),
        ["milyon"] = new(Kind.Scale, 1_000_000),
        ["milyar"] = new(Kind.Scale, 1_000_000_000),
        ["trilyon"] = new(Kind.Scale, 1_000_000_000_000),
    }.ToDictionary(pair => Fold(pair.Key), pair => pair.Value);

    // Case endings that keep a magnitude word a number word ("milyonu", "milyonunun", "milyonuna", "bini", "binlik", "yüzlük"). A million, a
    // billion or a trillion takes any ending except the plural ("milyonlarca" names no amount) and "milyoner", "milyarder" (a person). "bin" and
    // "yüz" take only the endings listed: "yüzde", "yüzünden", "binlerce", "bina" and "bindi" are other words. Known limit: "yüz yüze"
    // (face to face) reads "yüz" as a hundred and is refused.
    private static readonly string[] BinEndings = ["i", "e", "in", "de", "den", "lik"];

    private static readonly string[] Inflectable = ["milyon", "milyar", "trilyon", "bin", "yüz"];

    private static bool IsEnding(string stem, string rest) => stem switch
    {
        "milyon" or "milyar" or "trilyon" => !rest.StartsWith("lar", StringComparison.Ordinal)
            && !rest.StartsWith("ler", StringComparison.Ordinal) && !rest.StartsWith("er", StringComparison.Ordinal)
            && !rest.StartsWith("der", StringComparison.Ordinal),
        "bin" => Array.IndexOf(BinEndings, rest) >= 0,
        "yüz" => rest == "lük",
        _ => false,
    };

    /// <summary>True when every number written in words in the text has a value that equals one of the held values (sign ignored).</summary>
    public static bool AreAllowed(string text, IReadOnlySet<decimal> absoluteValues)
    {
        // An invisible format character (a zero-width space, a soft hyphen) may split two words or sit inside one, and the text cannot say
        // which: both readings are checked and either one that finds a number outside the scenario refuses the text.
        return Prepare(text, formatAsSpace: true) is { } spaced && AreAllowedIn(spaced, absoluteValues)
            && Prepare(text, formatAsSpace: false) is { } joined && AreAllowedIn(joined, absoluteValues);
    }

    /// <summary>
    /// The text as the word scan reads it: compatibility-composed (a decomposed "ü" or "İ" is one letter, a fullwidth "Ｍ" is "M"), without
    /// combining marks that stay, and with every invisible format character a space or dropped. Null when the text is not valid UTF-16
    /// (a lone surrogate): it cannot be read and is refused.
    /// </summary>
    private static string? Prepare(string text, bool formatAsSpace)
    {
        if (HasLoneSurrogate(text))
        {
            return null;
        }

        string normalized;
        try
        {
            normalized = text.Normalize(NormalizationForm.FormKC);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException)
        {
            // Fail closed: a text that cannot be normalized (or a host that cannot) is refused, never an error.
            return null;
        }

        var prepared = new StringBuilder(normalized.Length);
        foreach (var c in normalized)
        {
            // Invisible characters: format characters, a combining mark that stays (a combining grapheme joiner, a variation selector) and
            // the blank fillers that are letters or symbols (Hangul fillers, the braille blank). Read as a space or dropped.
            if (char.GetUnicodeCategory(c) is UnicodeCategory.NonSpacingMark or UnicodeCategory.Format || IsInvisibleFiller(c))
            {
                if (formatAsSpace)
                {
                    prepared.Append(' ');
                }
            }
            else
            {
                prepared.Append(c);
            }
        }

        return prepared.ToString();
    }

    internal static bool IsInvisibleFiller(char c) => c is (char)0x115F or (char)0x1160 or (char)0x3164 or (char)0xFFA0 or (char)0x2800;

    private static bool HasLoneSurrogate(string text)
    {
        for (var i = 0; i < text.Length; i++)
        {
            if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
            {
                i++;
            }
            else if (char.IsSurrogate(text[i]))
            {
                return true;
            }
        }

        return false;
    }

    private static bool AreAllowedIn(string text, IReadOnlySet<decimal> absoluteValues)
    {
        var run = new List<NumberWord>();
        var runEnd = 0;
        foreach (Match match in WordToken().Matches(text))
        {
            var isNumberWord = TryRead(Fold(match.Value), out var word);

            // A run goes on only across white space: a comma, a digit or any other word ends it.
            var continuesRun = isNumberWord && run.Count > 0 && IsWhiteSpace(text, runEnd, match.Index);
            if (!continuesRun)
            {
                if (!RunIsAllowed(run, absoluteValues))
                {
                    return false;
                }

                run.Clear();
            }

            if (isNumberWord)
            {
                run.Add(word);
                runEnd = match.Index + match.Length;
            }
        }

        return RunIsAllowed(run, absoluteValues);
    }

    private static bool RunIsAllowed(List<NumberWord> run, IReadOnlySet<decimal> absoluteValues)
    {
        if (run.Count == 0)
        {
            return true;
        }

        var hasMagnitude = run.Any(w => w.Kind is Kind.Hundred or Kind.Scale);
        if (run.Count == 1 && !hasMagnitude)
        {
            return true;
        }

        if (!TryValue(run, out var value))
        {
            return !hasMagnitude;
        }

        return absoluteValues.Contains(value);
    }

    private static bool IsWhiteSpace(string text, int start, int end)
    {
        for (var i = start; i < end; i++)
        {
            if (!char.IsWhiteSpace(text[i]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Lower case with the dotted and dotless I folded into one letter, without the culture (so the result does not depend on the host):
    /// "MİLYON", "MILYON", "milyon" and "mılyon" are one word, and so are "KIRK" and "kırk". The word list is folded the same way.
    /// <c>char.ToLowerInvariant</c> leaves "İ" (U+0130) unchanged, so the explicit arm is needed ("İKİ YÜZ" is read only with it). The
    /// other Turkish letters keep their marks: a spelling without them ("yuz", "dort", "uc") is not read (a known limit).
    /// </summary>
    private static string Fold(string word)
    {
        var folded = new StringBuilder(word.Length);
        foreach (var c in word)
        {
            folded.Append(c is 'I' or 'İ' or 'ı' ? 'i' : char.ToLowerInvariant(c));
        }

        return folded.ToString();
    }

    private static bool TryRead(string word, out NumberWord numberWord)
    {
        if (Words.TryGetValue(word, out numberWord))
        {
            return true;
        }

        foreach (var stem in Inflectable)
        {
            if (word.Length > stem.Length && word.StartsWith(stem, StringComparison.Ordinal) && IsEnding(stem, word[stem.Length..]))
            {
                numberWord = Words[stem];
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The value of a run: groups of at most three digits in the order [unit] yüz, tens, unit, each group followed by a larger scale
    /// word than the one before. Any other order ("iki üç", "yüz yüz", "bin milyon") has no value.
    /// </summary>
    private static bool TryValue(List<NumberWord> run, out decimal value)
    {
        const int Start = 0, AfterHundred = 2, AfterTens = 3, AfterUnit = 4;
        value = 0;
        long total = 0, group = 0, lastScale = long.MaxValue;
        long pendingUnit = -1;
        var stage = Start;
        var groupHasWords = false;
        foreach (var word in run)
        {
            switch (word.Kind)
            {
                case Kind.Unit:
                    if (pendingUnit >= 0 || stage == AfterUnit)
                    {
                        return false;
                    }

                    if (stage == Start)
                    {
                        pendingUnit = word.Value;
                    }
                    else
                    {
                        group += word.Value;
                        stage = AfterUnit;
                    }

                    break;
                case Kind.Hundred:
                    if (pendingUnit >= 0)
                    {
                        if (pendingUnit == 0)
                        {
                            return false;
                        }

                        group += pendingUnit * 100;
                        pendingUnit = -1;
                    }
                    else if (stage == Start)
                    {
                        group += 100;
                    }
                    else
                    {
                        return false;
                    }

                    stage = AfterHundred;
                    break;
                case Kind.Tens:
                    if (pendingUnit >= 0 || stage >= AfterTens)
                    {
                        return false;
                    }

                    group += word.Value;
                    stage = AfterTens;
                    break;
                default:
                    if (word.Value >= lastScale)
                    {
                        return false;
                    }

                    if (pendingUnit >= 0)
                    {
                        group += pendingUnit;
                    }

                    total += (groupHasWords ? group : 1) * word.Value;
                    lastScale = word.Value;
                    group = 0;
                    pendingUnit = -1;
                    stage = Start;
                    groupHasWords = false;
                    continue;
            }

            groupHasWords = true;
        }

        if (pendingUnit >= 0)
        {
            group += pendingUnit;
        }

        value = total + group;
        return true;
    }
}
