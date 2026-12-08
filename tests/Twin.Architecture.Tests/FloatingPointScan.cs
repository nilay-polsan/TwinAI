using System.Text.RegularExpressions;

namespace Twin.Architecture.Tests;

/// <summary>
/// Finds binary floating point in source lines (BR-1: money is <c>decimal</c>, never <c>float</c>/<c>double</c>). Only the code
/// part of a line counts: everything after <c>//</c> is a comment. The type names must stand alone as words, so <c>doubled</c>
/// is fine; <c>.Single()</c> (LINQ) is a call, not the type, so a name followed by <c>(</c> is skipped.
/// </summary>
internal static partial class FloatingPointScan
{
    // float / double keywords, System.Single / System.Double names, and number literals with an f or d suffix (0.1f, 1.5d, .5f, 1e3f).
    [GeneratedRegex(@"\b(float|double)\b|\b(Single|Double)\b(?!\s*\()|(?<!\w)(\d[\d_]*(\.\d[\d_]*)?|\.\d[\d_]*)([eE][+-]?\d+)?[fFdD]\b")]
    private static partial Regex Pattern();

    /// <summary>The offending lines as <c>number: text</c>; empty when the code has no binary floating point.</summary>
    public static IReadOnlyList<string> Offences(IEnumerable<string> lines) =>
        lines
            .Select((line, index) => (line, number: index + 1))
            .Where(x => Pattern().IsMatch(CodePart(x.line)))
            .Select(x => $"{x.number}: {x.line.Trim()}")
            .ToList();

    private static string CodePart(string line)
    {
        var comment = line.IndexOf("//", StringComparison.Ordinal);
        return comment < 0 ? line : line[..comment];
    }
}
