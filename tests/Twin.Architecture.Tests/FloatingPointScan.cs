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
/// method with no keyword, literal or name of its own is found by the second, semantic step (spec 0011): the sources are compiled
/// with the runtime's own assemblies and every expression whose type is <c>float</c> or <c>double</c> is an offence. A name or member
/// the compiler cannot resolve is a failure of its own ("çözülemedi"), never a quiet green.
/// </summary>
internal static class FloatingPointScan
{
    private static readonly HashSet<string> DoubleOnlyMathMembers =
    [
        "Pow", "Sqrt", "Cbrt", "Log", "Log2", "Log10", "Exp", "Sin", "Cos", "Tan", "Asin", "Acos", "Atan", "Atan2",
        "Sinh", "Cosh", "Tanh", "Asinh", "Acosh", "Atanh", "PI", "E", "Tau",
    ];

    private static readonly HashSet<string> TypeNames = ["Single", "Double"];

    // What ImplicitUsings adds in the projects (Directory.Build.props): the sources are compiled with the same global usings.
    private const string GlobalUsings =
        "global using global::System; global using global::System.Collections.Generic; global using global::System.IO; "
        + "global using global::System.Linq; global using global::System.Net.Http; global using global::System.Threading; "
        + "global using global::System.Threading.Tasks;";

    // The runtime's own assemblies, built once per test run (the expensive part): only those next to System.Private.CoreLib, so the
    // test project's other packages (xunit, Roslyn) cannot make a name ambiguous.
    private static readonly Lazy<IReadOnlyList<MetadataReference>> References = new(LoadReferences);

    private static IReadOnlyList<MetadataReference> LoadReferences()
    {
        var runtimeDirectory = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        var trusted = ((string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") ?? string.Empty).Split(Path.PathSeparator);
        return trusted
            .Where(path => string.Equals(Path.GetDirectoryName(path), runtimeDirectory, StringComparison.OrdinalIgnoreCase))
            .Where(path => Path.GetFileName(path).StartsWith("System.", StringComparison.Ordinal)
                           || Path.GetFileName(path).StartsWith("Microsoft.", StringComparison.Ordinal)
                           || Path.GetFileName(path) is "mscorlib.dll" or "netstandard.dll" or "WindowsBase.dll")
            .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))
            .ToList();
    }

    /// <summary>
    /// The offending lines of a set of files (name to source text) as <c>name:number: text</c>, once per line. Both steps run: the
    /// syntax rules of <see cref="Offences(IEnumerable{string})"/> and, on the compiled files together, the expression types.
    /// A line the compiler could not resolve is reported as <c>name:number: çözülemedi: text</c> unless it is an offence already.
    /// </summary>
    public static IReadOnlyList<string> Offences(IReadOnlyDictionary<string, string> files)
    {
        var trees = files.ToDictionary(file => file.Key, file => CSharpSyntaxTree.ParseText(file.Value, path: file.Key));
        var compilation = CSharpCompilation.Create(
            "TwinFloatingPointScan",
            trees.Values.Append(CSharpSyntaxTree.ParseText(GlobalUsings)),
            References.Value,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

        var result = new List<string>();
        foreach (var (name, text) in files)
        {
            var root = trees[name].GetRoot();
            var offending = SyntaxLines(root, text);
            var unresolved = new SortedSet<int>();
            var model = compilation.GetSemanticModel(trees[name]);
            foreach (var expression in root.DescendantNodes().OfType<ExpressionSyntax>())
            {
                if (IsNameofKeyword(model, expression))
                {
                    continue;
                }

                var type = model.GetTypeInfo(expression).Type;
                if (type is IErrorTypeSymbol)
                {
                    unresolved.Add(LineOf(text, expression.SpanStart));
                }
                else if (IsBinaryFloatingPoint(type))
                {
                    offending.Add(LineOf(text, expression.SpanStart));
                }
            }

            var lines = text.Split('\n');
            result.AddRange(offending.Select(index => $"{name}:{index + 1}: {lines[index].Trim()}"));
            result.AddRange(unresolved.Except(offending).Select(index => $"{name}:{index + 1}: çözülemedi: {lines[index].Trim()}"));
        }

        return result;
    }

    // The word "nameof" in nameof(x) is not a symbol, so the compiler gives it an error type: skipped, but only where the whole call
    // is a compile-time constant (a real nameof); a method of that name that does not exist still fails as unresolved.
    private static bool IsNameofKeyword(SemanticModel model, ExpressionSyntax expression) =>
        expression is IdentifierNameSyntax { Identifier.ValueText: "nameof", Parent: InvocationExpressionSyntax call }
        && call.Expression == expression
        && model.GetConstantValue(call).HasValue;

    // float, double and a nullable of them. The expression's own type is read, not the type it is converted to: TimeSpan.FromSeconds(5)
    // is a TimeSpan whatever overload the compiler picked for the argument.
    private static bool IsBinaryFloatingPoint(ITypeSymbol? type) => type switch
    {
        null => false,
        { SpecialType: SpecialType.System_Single or SpecialType.System_Double } => true,
        INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable => IsBinaryFloatingPoint(nullable.TypeArguments[0]),
        _ => false,
    };

    /// <summary>The offending lines as <c>number: text</c>, once per line; empty when the code has no binary floating point.</summary>
    public static IReadOnlyList<string> Offences(IEnumerable<string> lines)
    {
        var all = lines.ToList();
        var text = string.Join('\n', all);
        var offending = SyntaxLines(CSharpSyntaxTree.ParseText(text).GetRoot(), text);

        return offending.Select(index => $"{index + 1}: {all[index].Trim()}").ToList();
    }

    /// <summary>The zero-based numbers of the lines the syntax rules flag.</summary>
    private static SortedSet<int> SyntaxLines(SyntaxNode root, string text)
    {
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

        return offending;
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
