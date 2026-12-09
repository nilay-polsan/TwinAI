using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Twin.Architecture.Tests;

/// <summary>
/// Finds binary floating point in source lines (BR-1: money is <c>decimal</c>, never <c>float</c>/<c>double</c>). The text is parsed
/// into a real syntax tree, so comments and string contents are never read as code, while the code inside a string interpolation
/// hole is. What counts: the <c>float</c>/<c>double</c> keywords, the <c>System.Single</c>/<c>System.Double</c> type names, a number
/// literal that is a float or a double (<c>0.1f</c>, <c>1.5d</c>, <c>.5</c>, <c>2.0</c>, <c>1e5</c>), <c>Convert.ToDouble</c>/
/// <c>ToSingle</c>, and the <c>Math</c> members that only exist for double (<c>Pow</c>, <c>Sqrt</c>, ...). <c>Math.Round</c> and
/// the other members that have a decimal overload are fine, so is LINQ <c>.Single()</c>. Not found: a double that comes out of a
/// method with no keyword, literal or name of its own (that needs type analysis, out of scope, spec 0008).
/// </summary>
internal static class FloatingPointScan
{
    private static readonly HashSet<string> DoubleOnlyMathMembers =
    [
        "Pow", "Sqrt", "Cbrt", "Log", "Log2", "Log10", "Exp", "Sin", "Cos", "Tan", "Asin", "Acos", "Atan", "Atan2",
        "Sinh", "Cosh", "Tanh", "Asinh", "Acosh", "Atanh", "PI", "E", "Tau",
    ];

    private static readonly HashSet<string> TypeNames = ["Single", "Double"];

    /// <summary>Plan 0011 step 1 (red first): the semantic scan is not written yet.</summary>
    public static IReadOnlyList<string> Offences(IReadOnlyDictionary<string, string> files) =>
        throw new NotImplementedException();

    /// <summary>The offending lines as <c>number: text</c>, once per line; empty when the code has no binary floating point.</summary>
    public static IReadOnlyList<string> Offences(IEnumerable<string> lines)
    {
        var all = lines.ToList();
        var text = string.Join('\n', all);
        var root = CSharpSyntaxTree.ParseText(text).GetRoot();

        var offending = new SortedSet<int>();
        foreach (var node in root.DescendantNodes())
        {
            if (Offender(node) is { } at)
            {
                offending.Add(LineOf(text, at.SourceSpan.Start));
            }
        }

        // Text that does not parse (a broken file, a fragment) leaves tokens outside the tree as "skipped"; they are read too,
        // by their own shape only, so that unparsable code is never a blind spot.
        foreach (var token in root.DescendantTrivia().Where(t => t.IsKind(SyntaxKind.SkippedTokensTrivia)).SelectMany(t => t.GetStructure()!.DescendantTokens()))
        {
            if (IsFloatingToken(token))
            {
                offending.Add(LineOf(text, token.SpanStart));
            }
        }

        return offending.Select(index => $"{index + 1}: {all[index].Trim()}").ToList();
    }

    // The line is counted on the newline character alone: Roslyn also ends a line at U+0085, U+2028 and U+2029, which would shift
    // the number (and run past the end of the list) for a source file that holds one inside a comment or a string.
    private static int LineOf(string text, int position)
    {
        var line = 0;
        for (var i = 0; i < position; i++)
        {
            if (text[i] == '\n')
            {
                line++;
            }
        }

        return line;
    }

    /// <summary>Where the offence is, or null when the node is fine.</summary>
    private static Location? Offender(SyntaxNode node) => node switch
    {
        PredefinedTypeSyntax t when t.Keyword.IsKind(SyntaxKind.FloatKeyword) || t.Keyword.IsKind(SyntaxKind.DoubleKeyword) => t.GetLocation(),
        LiteralExpressionSyntax l when l.IsKind(SyntaxKind.NumericLiteralExpression) && l.Token.Value is float or double => l.GetLocation(),
        IdentifierNameSyntax i when IsFloatingTypeName(i) => i.GetLocation(),
        MemberAccessExpressionSyntax m when IsDoubleOnlyMember(m) => m.Name.GetLocation(),
        _ => null,
    };

    private static bool IsFloatingToken(SyntaxToken token) =>
        token.IsKind(SyntaxKind.FloatKeyword) || token.IsKind(SyntaxKind.DoubleKeyword)
        || token.Value is float or double
        || (token.IsKind(SyntaxKind.IdentifierToken) && (TypeNames.Contains(token.ValueText) || token.ValueText == "MathF"));

    private static bool IsFloatingTypeName(IdentifierNameSyntax name)
    {
        var text = name.Identifier.ValueText;
        if (text == "MathF")
        {
            return true;
        }

        if (!TypeNames.Contains(text))
        {
            return false;
        }

        return name.Parent switch
        {
            // items.Single() and items?.Single(): a member of something else. System.Single: the type, qualified.
            MemberBindingExpressionSyntax b when b.Name == name => false,
            MemberAccessExpressionSyntax m when m.Name == name => IsSystem(m.Expression),
            QualifiedNameSyntax q when q.Right == name => IsSystem(q.Left),
            // Single(x): a call to something with that name, not the type.
            InvocationExpressionSyntax call when call.Expression == name => false,
            _ => true,
        };
    }

    private static bool IsSystem(SyntaxNode left) => left.ToString() is "System" or "global::System";

    private static bool IsDoubleOnlyMember(MemberAccessExpressionSyntax access)
    {
        var owner = access.Expression.ToString();
        var member = access.Name.Identifier.ValueText;
        return owner switch
        {
            "Convert" or "System.Convert" or "global::System.Convert" => member is "ToDouble" or "ToSingle",
            "Math" or "System.Math" or "global::System.Math" => DoubleOnlyMathMembers.Contains(member),
            _ => false,
        };
    }
}
