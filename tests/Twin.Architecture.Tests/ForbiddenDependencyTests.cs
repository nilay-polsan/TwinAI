using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NetArchTest.Rules;

namespace Twin.Architecture.Tests;

/// <summary>
/// docs/architecture.md, "Forbidden dependencies" 1-3. Project references are read from the project
/// files (an unused reference leaves no trace in the compiled assembly); type-level dependencies are
/// checked with NetArchTest; the engine's source is scanned for clock, randomness and I/O.
/// </summary>
public class ForbiddenDependencyTests
{
    private static readonly string[] BannedNamespacesForCore =
    [
        "Microsoft.EntityFrameworkCore",
        "Microsoft.AspNetCore",
        "Npgsql",
        "System.Net.Http",
        "System.Data",
    ];

    private static readonly string[] BannedSourceTokensInSimulation =
    [
        "DateTime.Now", "DateTime.UtcNow", "DateTime.Today", "DateTimeOffset.Now", "DateTimeOffset.UtcNow",
        "TimeProvider", "new Random(", "Random.Shared", "Guid.NewGuid", "RandomNumberGenerator",
        "System.IO", "File.", "HttpClient", "Environment.",
    ];

    [Fact]
    public void Architecture_Forbidden_Dependencies_1_Simulation_References_Nothing()
    {
        var csproj = RepoLayout.SrcProject("Twin.Simulation");

        Assert.Empty(RepoLayout.ProjectReferences(csproj));
        Assert.Empty(RepoLayout.PackageReferences(csproj));
    }

    [Fact]
    public void Architecture_Forbidden_Dependencies_1_Simulation_Types_Avoid_Web_Data_And_Http()
    {
        var result = Types.InAssembly(Assembly.Load("Twin.Simulation"))
            .ShouldNot().HaveDependencyOnAny([.. BannedNamespacesForCore, "Twin.Domain", "Twin.Application", "Twin.Infrastructure", "Twin.Web"])
            .GetResult();

        Assert.True(result.IsSuccessful, Describe(result));
    }

    [Fact]
    public void Architecture_Forbidden_Dependencies_1_Simulation_Source_Has_No_Clock_Randomness_Or_Io()
    {
        var offences = RepoLayout.SourceFiles("Twin.Simulation")
            .SelectMany(file => File.ReadLines(file)
                .Select((line, index) => (file, line, number: index + 1))
                .Where(x => BannedSourceTokensInSimulation.Any(t => x.line.Contains(t, StringComparison.Ordinal))))
            .Select(x => $"{Path.GetFileName(x.file)}:{x.number}: {x.line.Trim()}")
            .ToList();

        Assert.True(offences.Count == 0, "Forbidden token in Twin.Simulation: " + string.Join(" | ", offences));
    }

    // The reference reader must give the same names for Windows- and Linux-style paths (regression: CI on Linux).
    [Theory]
    [InlineData("..\\Twin.Domain\\Twin.Domain.csproj", "Twin.Domain")]
    [InlineData("../Twin.Simulation/Twin.Simulation.csproj", "Twin.Simulation")]
    public void Architecture_Project_Reference_Names_Do_Not_Depend_On_The_Path_Separator(string include, string expected)
    {
        Assert.Equal(expected, RepoLayout.ProjectNameOf(include));
    }

    [Fact]
    public void Architecture_Forbidden_Dependencies_2_Domain_References_Nothing()
    {
        var csproj = RepoLayout.SrcProject("Twin.Domain");

        Assert.Empty(RepoLayout.ProjectReferences(csproj));
        Assert.Empty(RepoLayout.PackageReferences(csproj));
    }

    [Fact]
    public void Architecture_Forbidden_Dependencies_2_Domain_Types_Avoid_Other_Layers_And_Frameworks()
    {
        var result = Types.InAssembly(Assembly.Load("Twin.Domain"))
            .ShouldNot().HaveDependencyOnAny([.. BannedNamespacesForCore, "Twin.Simulation", "Twin.Application", "Twin.Infrastructure", "Twin.Web"])
            .GetResult();

        Assert.True(result.IsSuccessful, Describe(result));
    }

    [Fact]
    public void Architecture_Forbidden_Dependencies_3_Only_Web_References_Infrastructure()
    {
        var referencing = new[] { "Twin.Domain", "Twin.Simulation", "Twin.Application", "Twin.Infrastructure", "Twin.Web" }
            .Where(p => RepoLayout.ProjectReferences(RepoLayout.SrcProject(p)).Contains("Twin.Infrastructure"))
            .ToList();

        Assert.Equal(["Twin.Web"], referencing);
    }

    [Fact]
    public void Architecture_Forbidden_Dependencies_3_Application_Depends_Only_On_Domain_And_Simulation()
    {
        var references = RepoLayout.ProjectReferences(RepoLayout.SrcProject("Twin.Application"));

        Assert.Empty(references.Except(["Twin.Domain", "Twin.Simulation"]));
    }

    [Fact]
    public void Architecture_Forbidden_Dependencies_3_Application_Types_Avoid_Infrastructure_And_Web()
    {
        var result = Types.InAssembly(Assembly.Load("Twin.Application"))
            .ShouldNot().HaveDependencyOnAny("Twin.Infrastructure", "Twin.Web", "Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore", "Npgsql")
            .GetResult();

        Assert.True(result.IsSuccessful, Describe(result));
    }

    // BR-1 / spec 0007: money is decimal in the layers that compute and carry it; a float or double slipping in must turn a test red.
    [Theory]
    [InlineData("double x = 1;")]
    [InlineData("float y;")]
    [InlineData("var s = Single.MaxValue;")]
    [InlineData("var d = Double.Parse(text);")]
    [InlineData("var total = (decimal)(double)amount;")]
    [InlineData("var r = 0.1f;")]
    [InlineData("var r = 1.5d;")]
    [InlineData("var r = .5f;")]
    [InlineData("var r = 1e3f;")]
    [InlineData("var r = 100_000d;")]
    [InlineData("float[] values;")]
    [InlineData("double? maybe = null;")]
    [InlineData("var list = new List<double>();")]
    [InlineData("var r = 1.0e5d;")]
    [InlineData("var r = 1F;")]
    // spec 0008 (B-16): bare literals, conversions, double-only Math members, literals inside an interpolation hole
    [InlineData("var r = 0.5;")]
    [InlineData("var r = 2.0;")]
    [InlineData("var r = .5;")]
    [InlineData("var r = 1e5;")]
    [InlineData("var r = 1E-3;")]
    [InlineData("var r = 1_000.5;")]
    [InlineData("var x = Convert.ToDouble(a);")]
    [InlineData("var x = Convert.ToSingle(a);")]
    [InlineData("var x = Math.Pow(a, 2);")]
    [InlineData("var x = Math.Sqrt(a);")]
    [InlineData("var x = Math.Log(a);")]
    [InlineData("var x = Math.PI;")]
    [InlineData("var s = $\"{x * 0.5}\";")]
    [InlineData("var s = $\"{(double)x}\";")]
    [InlineData("/* note */ var d = 0.5;")]
    [InlineData("var x = global::System.Math.Pow(a, 2);")]
    [InlineData("var x = global::System.Convert.ToDouble(a);")]
    public void Architecture_Money_Layers_Floating_Point_Scan_Flags_Float_And_Double(string line)
    {
        Assert.Single(FloatingPointScan.Offences([line]));
    }

    [Theory]
    [InlineData("var doubled = 1;")]
    [InlineData("int floating = 2;")]
    [InlineData("class Doublet { }")]
    [InlineData("// double is not allowed here")]
    [InlineData("var x = 1; // double trick")]
    [InlineData("var one = items.Single();")]
    [InlineData("var n = 0xFD;")]
    [InlineData("var id = x1f;")]
    [InlineData("decimal rate = 0.2m;")]
    [InlineData("var m = 12m;")]
    // spec 0008 (B-16): decimal and integer literals, block comments, strings, decimal-safe Math and Convert members
    [InlineData("var r = 0.5m;")]
    [InlineData("var r = 12M;")]
    [InlineData("var r = 12;")]
    [InlineData("var n = 0x1F;")]
    [InlineData("/* double 0.5 */")]
    [InlineData("var s = \"double check\";")]
    [InlineData("var s = \"0.5\";")]
    [InlineData("var s = $\"total {x}\";")]
    [InlineData("var x = Math.Round(a, 2);")]
    [InlineData("var x = Math.Abs(a);")]
    [InlineData("var x = Math.Min(a, b);")]
    [InlineData("var x = Math.Max(a, b);")]
    [InlineData("var x = Math.Floor(a);")]
    [InlineData("var x = Math.Ceiling(a);")]
    [InlineData("var x = Math.Truncate(a);")]
    [InlineData("var x = Math.Sign(a);")]
    [InlineData("var x = Convert.ToDecimal(a);")]
    [InlineData("var x = Convert.ToInt32(a);")]
    [InlineData("var x = items?.Single();")]
    public void Architecture_Money_Layers_Floating_Point_Scan_Ignores_Words_Comments_And_Linq(string line)
    {
        Assert.Empty(FloatingPointScan.Offences([line]));
    }

    [Fact]
    public void Architecture_Money_Layers_Floating_Point_Scan_Reports_The_Line_Number()
    {
        Assert.Equal(["3: double x;"], FloatingPointScan.Offences(["a", "b", "double x;"]));
    }

    // A block comment or a verbatim string that spans lines hides its content; the line number still counts every line.
    [Fact]
    public void Architecture_Money_Layers_Floating_Point_Scan_Reads_Multi_Line_Comments_And_Strings_As_Text()
    {
        string[] lines = ["/*", "double x = 0.5;", "*/", "var t = @\"", "float y", "\";", "float z;"];

        Assert.Equal(["7: float z;"], FloatingPointScan.Offences(lines));
    }

    // Fix-1 F-4: U+2028, U+2029 and U+0085 end a line for Roslyn but not for the file; the reported number is the file's line.
    [Theory]
    [InlineData("\u2028")]
    [InlineData("\u2029")]
    [InlineData("\u0085")]
    public void Architecture_Money_Layers_Floating_Point_Scan_Counts_Lines_On_The_Newline_Character_Only(string separator)
    {
        string[] lines = ["// a" + separator + "b", "double x;"];

        Assert.Equal(["2: double x;"], FloatingPointScan.Offences(lines));
    }

    [Fact]
    public void Architecture_Money_Layers_Floating_Point_Scan_Reports_One_Entry_Per_Offending_Line()
    {
        Assert.Equal(["1: var x = (decimal)Math.Sqrt((double)a * 0.5);"], FloatingPointScan.Offences(["var x = (decimal)Math.Sqrt((double)a * 0.5);"]));
    }

    // Spec 0011: the scan also reads the compiler's types, so a double that has no keyword, literal or name of its own is found.
    // One source file per scan, written on a single line so the reported line number is 1.
    private static string Wrap(string statement, string usings = "") =>
        usings + "class C { void Run(decimal a, decimal d, int x, string s, IEnumerable<int> items) { " + statement + " } }";

    private static IReadOnlyList<string> Scan(string source) =>
        FloatingPointScan.Offences(new Dictionary<string, string> { ["A.cs"] = source });

    // AC-1: no keyword, literal or name of the syntax rules; only the type of the expression gives it away.
    [Theory]
    [InlineData("var x2 = decimal.ToDouble(d);")]
    [InlineData("var t = TimeSpan.FromSeconds(1).TotalSeconds;")]
    [InlineData("var r = Random.Shared.NextDouble();")]
    public void Architecture_Money_Layers_Floating_Point_Scan_Finds_A_Double_By_Its_Type(string statement)
    {
        var source = Wrap(statement);

        Assert.Empty(FloatingPointScan.Offences([source])); // the syntax rules alone do not see it
        Assert.Equal(["A.cs:1: " + source], Scan(source));
    }

    // AC-2: using static and an alias; the decimal counterparts are fine.
    [Theory]
    [InlineData("using static System.Math; ", "var y = Pow(x, 2);")]
    [InlineData("using static System.Convert; ", "var y = ToDouble(s);")]
    [InlineData("using M = System.Math; ", "var y = M.Sqrt(x);")]
    public void Architecture_Money_Layers_Floating_Point_Scan_Finds_Double_Members_Called_Through_Using_Static_And_Alias(string usings, string statement)
    {
        var source = Wrap(statement, usings);

        Assert.Empty(FloatingPointScan.Offences([source]));
        Assert.Equal(["A.cs:1: " + source], Scan(source));
    }

    [Theory]
    [InlineData("using static System.Math; ", "var y = Round(a, 2);")]
    [InlineData("", "var y = decimal.Round(a, 2);")]
    [InlineData("using M = System.Math; ", "var y = M.Round(a, 2);")]
    public void Architecture_Money_Layers_Floating_Point_Scan_Accepts_The_Decimal_Counterparts(string usings, string statement)
    {
        Assert.Empty(Scan(Wrap(statement, usings)));
    }

    // AC-3: a member defined in another file is resolved.
    [Fact]
    public void Architecture_Money_Layers_Floating_Point_Scan_Resolves_Members_Defined_In_Another_File()
    {
        var files = new Dictionary<string, string>
        {
            ["A.cs"] = "public class Helper { public static decimal Rate() => 0.2m; public static double Raw() => 1; }",
            ["B.cs"] = "class UsesRaw { void M() { var v = Helper.Raw(); } }",
            ["C.cs"] = "class UsesRate { void M() { var v = Helper.Rate(); } }",
        };

        var offences = FloatingPointScan.Offences(files);

        Assert.Contains("B.cs:1: class UsesRaw { void M() { var v = Helper.Raw(); } }", offences);
        Assert.DoesNotContain(offences, o => o.StartsWith("C.cs:", StringComparison.Ordinal));
    }

    // AC-4: what cannot be resolved is a failure of its own, never a quiet green.
    [Theory]
    [InlineData("var q = Bilinmeyen.Hesapla();")]
    [InlineData("var q = nameof(a, a);")] // not a real nameof: the exception for the word "nameof" must not hide it
    [InlineData("var q = s.Bilinmeyen;")]
    public void Architecture_Money_Layers_Floating_Point_Scan_Fails_On_What_It_Cannot_Resolve(string statement)
    {
        var source = Wrap(statement);

        Assert.Equal(["A.cs:1: çözülemedi: " + source], Scan(source));
    }

    // AC-5: lawful code stays green.
    [Theory]
    [InlineData("var y = Math.Round(a, 2);")]
    [InlineData("var y = decimal.Round(a, 2);")]
    [InlineData("var y = Math.Abs(a);")]
    [InlineData("var y = Math.Min(a, a);")]
    [InlineData("var y = items.Count();")]
    [InlineData("var y = items.Single();")]
    [InlineData("var y = s.Length;")]
    [InlineData("var y = TimeSpan.FromSeconds(5);")]
    [InlineData("var y = nameof(a);")]
    public void Architecture_Money_Layers_Floating_Point_Scan_Accepts_Lawful_Code_Without_A_Compiler_Complaint(string statement)
    {
        Assert.Empty(Scan(Wrap(statement)));
    }

    // AC-6: one record per line, even when a keyword and a double expression share the line.
    [Fact]
    public void Architecture_Money_Layers_Floating_Point_Scan_Reports_A_Line_Once_And_With_The_File_Name()
    {
        var source = Wrap("double z = decimal.ToDouble(d);");

        Assert.Equal(["A.cs:1: " + source], Scan(source));
    }

    // VERIFY G1: the double is the call itself, not a `var` that takes its type; the syntax rules do not see it either.
    [Theory]
    [InlineData("System.Console.WriteLine(decimal.ToDouble(d));")]
    [InlineData("var y = (decimal)decimal.ToDouble(d);")]
    public void Architecture_Money_Layers_Floating_Point_Scan_Finds_A_Double_Call_That_Is_Not_Assigned_To_A_Var(string statement)
    {
        var source = Wrap(statement);

        Assert.Empty(FloatingPointScan.Offences([source]));
        Assert.Equal(["A.cs:1: " + source], Scan(source));
    }

    // VERIFY G2: the expression's own type is read, not the type an argument is converted to (the int 1 becomes a double argument).
    [Fact]
    public void Architecture_Money_Layers_Floating_Point_Scan_Reads_The_Expression_Type_Not_The_Converted_Type()
    {
        Assert.Empty(Scan(Wrap("var y = BitConverter.DoubleToInt64Bits(1);")));
    }

    // VERIFY G3: a line that is an offence and also holds something unresolved is one record, not two.
    [Fact]
    public void Architecture_Money_Layers_Floating_Point_Scan_Reports_An_Offence_That_Is_Also_Unresolved_Once()
    {
        var source = Wrap("double z = decimal.ToDouble(Bilinmeyen);");

        Assert.Equal(["A.cs:1: " + source], Scan(source));
    }

    // VERIFY G3: a file with Windows line ends reports the trimmed line, with no carriage return left in the message.
    [Fact]
    public void Architecture_Money_Layers_Floating_Point_Scan_Reports_Lines_Of_A_File_With_Windows_Line_Ends_Without_A_Carriage_Return()
    {
        var newline = ((char)13).ToString() + (char)10;
        var source = "class C {" + newline + "    void Run(decimal d) { var x = decimal.ToDouble(d); }" + newline + "}";

        var offences = Scan(source);

        Assert.Equal(["A.cs:2: void Run(decimal d) { var x = decimal.ToDouble(d); }"], offences);
        Assert.DoesNotContain(offences, o => o.Contains((char)13));
    }

    // VERIFY G3: a double expression on its own line of a multi-line statement is reported at that line (and the `var` on its own line).
    [Fact]
    public void Architecture_Money_Layers_Floating_Point_Scan_Reports_The_Line_Of_Each_Double_Expression_In_A_Multi_Line_Statement()
    {
        var source = string.Join((char)10, "class C {", "    void Run(decimal d) {", "        var x =", "            decimal.ToDouble(d);", "    }", "}");

        Assert.Equal(["A.cs:3: var x =", "A.cs:4: decimal.ToDouble(d);"], Scan(source));
    }

    // Spec 0015: a type that CONTAINS float or double is a double too, and a compile error is never a quiet green. The sources of these
    // examples carry a helper, a `Consume` method and a decimal list, written on one line so the reported line number is 1.
    private static string WrapC(string statement) =>
        "class Helper { public static decimal Rate(decimal r) => r; } class C { static void Consume(object o) { } "
        + "void Run(decimal a, decimal d, int x, string s, IEnumerable<int> items, IEnumerable<decimal> ds) { " + statement + " } }";

    // AC-1: collections and generic types; no keyword, literal or name of the syntax rules, so only the type gives them away.
    [Theory]
    [InlineData("var l = ds.Select(decimal.ToDouble).ToArray();")]
    [InlineData("var e = ds.Select(decimal.ToDouble);")]
    [InlineData("var m = ds.ToDictionary(k => k, k => decimal.ToDouble(k));")]
    [InlineData("Consume(ds.Select(decimal.ToDouble).ToArray());")]
    public void Architecture_Money_Layers_Floating_Point_Scan_Finds_A_Collection_Of_Doubles(string statement)
    {
        var source = WrapC(statement);

        Assert.Empty(FloatingPointScan.Offences([source]));
        Assert.Equal(["A.cs:1: " + source], Scan(source));
    }

    // AC-2: tuples, tasks and arrays whose element type is double; Array.ConvertAll gives an array with nothing else on the line to see.
    [Theory]
    [InlineData("var t = (1, decimal.ToDouble(d));")]
    [InlineData("var u = (decimal.ToDouble(d), 1);")]
    [InlineData("var q = Task.FromResult(decimal.ToDouble(d));")]
    [InlineData("var z = ds.Select(decimal.ToDouble).Zip(items).First();")]
    [InlineData("var c = Array.ConvertAll(ds.ToArray(), decimal.ToDouble);")]
    public void Architecture_Money_Layers_Floating_Point_Scan_Finds_Doubles_Inside_Tuples_Tasks_And_Arrays(string statement)
    {
        var source = WrapC(statement);

        Assert.Empty(FloatingPointScan.Offences([source]));
        Assert.Equal(["A.cs:1: " + source], Scan(source));
    }

    // AC-3: the natural type of a method group is Func<decimal, double>; it is found where it is declared, not where it is used.
    [Fact]
    public void Architecture_Money_Layers_Floating_Point_Scan_Finds_The_Natural_Type_Of_A_Method_Group()
    {
        var source = WrapC("var f = decimal.ToDouble;");

        Assert.Empty(FloatingPointScan.Offences([source]));
        Assert.Equal(["A.cs:1: " + source], Scan(source));
    }

    // AC-4: a compile error whose expression still has a sound type is reported with its own message, once per line.
    [Theory]
    [InlineData("var r = Helper.Rate(1, 2, 3);", "CS1501")] // a single candidate, wrong number of arguments: the call keeps the type decimal
    [InlineData("int n = s;", "CS0029")] // a string where an int is expected
    public void Architecture_Money_Layers_Floating_Point_Scan_Fails_On_A_Compile_Error_Even_When_Every_Type_Looks_Sound(string statement, string code)
    {
        var source = WrapC(statement);

        var offences = Scan(source);

        var record = Assert.Single(offences);
        Assert.StartsWith($"A.cs:1: derleme hatası {code}: ", record);
        Assert.EndsWith(source, record);
    }

    // The exception of the compile error rule: a partial method that a source generator fills ([GeneratedRegex]).
    [Theory]
    [InlineData("using System.Text.RegularExpressions; partial class G { [GeneratedRegex(\"a\")] private static partial Regex R(); }")]
    [InlineData("partial class G { [System.Text.RegularExpressions.GeneratedRegex(\"a\")] private static partial System.Text.RegularExpressions.Regex R(); }")]
    [InlineData("partial class G { [System.Text.RegularExpressions.GeneratedRegexAttribute(\"a\")] private static partial System.Text.RegularExpressions.Regex R(); }")]
    public void Architecture_Money_Layers_Floating_Point_Scan_Does_Not_Fail_On_A_Partial_Method_A_Source_Generator_Fills(string source)
    {
        Assert.Empty(Scan(source));
    }

    [Fact]
    public void Architecture_Money_Layers_Floating_Point_Scan_Fails_On_A_Partial_Method_Without_A_Body_And_Without_The_Generator_Attribute()
    {
        const string source = "partial class G { private static partial int R(); }";

        var record = Assert.Single(Scan(source));

        Assert.StartsWith("A.cs:1: derleme hatası CS8795: ", record);
    }

    [Fact]
    public void Architecture_Money_Layers_Floating_Point_Scan_Reports_A_Line_With_An_Offence_And_A_Compile_Error_Once_As_The_Offence()
    {
        var source = WrapC("double z = s;");

        Assert.Equal(["A.cs:1: " + source], Scan(source));
    }

    // Review round 1, Info 2: a type that holds a double, pinned with nothing else on the line to give it away. The declaration is on
    // line 1 (where the double comes from); the use on line 2 holds no keyword, literal, name or call of its own, so only the TYPE of
    // the variable can report line 2.
    [Theory]
    [InlineData("var t = ds.Select(decimal.ToDouble).Zip(items, (p, q) => (P: p, Q: q)).First();", "Consume(t);")] // a tuple with named elements
    [InlineData("var t = ds.Select(decimal.ToDouble).Zip(items).Select(z => (ValueTuple<double, int>?)z).First();", "Consume(t);")] // a nullable tuple
    [InlineData("var t = ds.Select(decimal.ToDouble).Zip(items).Select(z => (z, 1)).First();", "Consume(t);")] // a tuple inside a tuple
    [InlineData("var m = new[,] { { decimal.ToDouble(d) } };", "Consume(m);")] // a multi-dimensional array
    [InlineData("var m = new[] { ds.Select(decimal.ToDouble).ToArray() };", "Consume(m);")] // a jagged array
    public void Architecture_Money_Layers_Floating_Point_Scan_Finds_A_Type_That_Holds_A_Double_On_The_Line_Where_It_Is_Used(string declaration, string use)
    {
        var source = WrapC(declaration + "\n" + use);

        Assert.DoesNotContain(FloatingPointScan.Offences(source.Split('\n')), o => o.StartsWith("2:", StringComparison.Ordinal));
        Assert.Contains(Scan(source), o => o.StartsWith("A.cs:2: ", StringComparison.Ordinal));
    }

    // Review round 1, Low 1: a type nested deeper than the scan reads is red, never a quiet green (the depth cap is 8).
    [Theory]
    [InlineData("decimal.ToDouble(d)")] // a double at the bottom of nine tasks
    [InlineData("a")] // nothing binary at all: too deep to tell, so it is red too (a conservative limit)
    public void Architecture_Money_Layers_Floating_Point_Scan_Fails_On_A_Type_Nested_Deeper_Than_It_Reads(string innermost)
    {
        var inner = innermost;
        for (var i = 0; i < 9; i++)
        {
            inner = $"Task.FromResult({inner})";
        }

        var source = WrapC($"var n = {inner};\nConsume(n);");

        Assert.Contains(Scan(source), o => o.StartsWith("A.cs:2: ", StringComparison.Ordinal));
    }

    // Review round 2, Info: the cap is pinned exactly. A type whose innermost argument sits at depth 7 or 8 is read; depth 9 is the red case above.
    [Theory]
    [InlineData(7)]
    [InlineData(8)]
    public void Architecture_Money_Layers_Floating_Point_Scan_Reads_Eight_Levels_Of_Nesting_Without_Complaint(int wrappers)
    {
        var inner = "a";
        for (var i = 0; i < wrappers; i++)
        {
            inner = $"Task.FromResult({inner})";
        }

        Assert.Empty(Scan(WrapC($"var n = {inner};\nConsume(n);")));
    }

    // Review round 1, Low 2: a type nested inside a generic type (the Values of a dictionary of doubles) holds its outer type's arguments.
    [Theory]
    [InlineData("ValueCollection")]
    [InlineData("Enumerator")]
    public void Architecture_Money_Layers_Floating_Point_Scan_Reads_The_Type_Arguments_Of_The_Type_A_Nested_Type_Sits_In(string nestedName)
    {
        var compilation = CSharpCompilation.Create("T", [], FloatingPointScan.RuntimeReferences);
        var dictionary = compilation.GetTypeByMetadataName("System.Collections.Generic.Dictionary`2")!;
        var text = compilation.GetSpecialType(SpecialType.System_String);

        var ofDoubles = dictionary.Construct(text, compilation.GetSpecialType(SpecialType.System_Double));
        var ofDecimals = dictionary.Construct(text, compilation.GetSpecialType(SpecialType.System_Decimal));

        Assert.True(FloatingPointScan.IsBinaryFloatingPoint(ofDoubles.GetTypeMembers(nestedName).Single()));
        Assert.False(FloatingPointScan.IsBinaryFloatingPoint(ofDecimals.GetTypeMembers(nestedName).Single()));
    }

    // Review round 1, Low 3: only the real [GeneratedRegex] of System.Text.RegularExpressions is a generator partial. An attribute of the
    // same name that the source declares itself (alone or under another namespace) fills nothing: the partial method is still an error.
    [Theory]
    [InlineData("class GeneratedRegexAttribute : Attribute { public GeneratedRegexAttribute(string p) { } } partial class G { [GeneratedRegex(\"a\")] private static partial int R(); }")]
    [InlineData("namespace My.Other { class GeneratedRegexAttribute : Attribute { public GeneratedRegexAttribute(string p) { } } } partial class G { [My.Other.GeneratedRegex(\"a\")] private static partial int R(); }")]
    [InlineData("namespace System.Text.RegularExpressions { class GeneratedRegexAttribute : Attribute { public GeneratedRegexAttribute(string p) { } } } partial class G { [System.Text.RegularExpressions.GeneratedRegex(\"a\")] private static partial int R(); }")] // Review round 2: same namespace, declared by the source
    public void Architecture_Money_Layers_Floating_Point_Scan_Fails_On_A_Partial_Method_With_An_Attribute_Of_The_Same_Name_That_Is_Not_The_Generator(string source)
    {
        Assert.Contains(Scan(source), o => o.Contains("derleme hatası CS8795"));
    }

    // AC-5: the examples B-19 listed.
    [Theory]
    [InlineData("Func<decimal, object> f = z => (float)z;")]
    [InlineData("var v = a > 0 ? decimal.ToDouble(a) : 0;")]
    public void Architecture_Money_Layers_Floating_Point_Scan_Finds_A_Float_In_A_Lambda_And_A_Double_In_A_Ternary(string statement)
    {
        var source = WrapC(statement);

        Assert.Equal(["A.cs:1: " + source], Scan(source));
    }

    [Fact]
    public void Architecture_Money_Layers_Floating_Point_Scan_Fails_On_Nameof_Of_A_Name_That_Does_Not_Exist()
    {
        var source = WrapC("var s2 = nameof(Bogus);");

        Assert.Equal(["A.cs:1: çözülemedi: " + source], Scan(source));
    }

    // AC-6: generic types with decimal, int and string stay green.
    [Theory]
    [InlineData("var l = ds.Select(x => x).ToList();")]
    [InlineData("var m = new Dictionary<string, decimal>();")]
    [InlineData("var t = (1, d);")]
    [InlineData("var k = Task.FromResult(a);")]
    [InlineData("var h = decimal.Negate;")]
    [InlineData("var e = items.Where(i => i > 0);")]
    [InlineData("var c = Array.ConvertAll(ds.ToArray(), decimal.Negate);")]
    public void Architecture_Money_Layers_Floating_Point_Scan_Accepts_Generic_Types_Of_Decimal_Int_And_String(string statement)
    {
        Assert.Empty(Scan(WrapC(statement)));
    }

    // VERIFY round 1: an array of decimal, int or string in a method body is lawful. Roslyn gives the omitted size of `new T[] { ... }`
    // an error type, which must not be reported as unresolved.
    [Theory]
    [InlineData("decimal[] v = null!;")]
    [InlineData("var v = new decimal[] { d };")]
    [InlineData("var v = new decimal[2][];")]
    [InlineData("var v = new List<decimal[]>();")]
    [InlineData("var v = new Dictionary<string, decimal[]>();")]
    [InlineData("string[] v = null!;")]
    [InlineData("var v = new int[] { 1 };")]
    public void Architecture_Money_Layers_Floating_Point_Scan_Accepts_Arrays_Of_Decimal_Int_And_String(string statement)
    {
        Assert.Empty(Scan(WrapC(statement)));
    }

    // The skip of the omitted array size hides nothing: an array of doubles is still found and a real error inside the braces still fails.
    [Fact]
    public void Architecture_Money_Layers_Floating_Point_Scan_Still_Finds_An_Array_Of_Doubles_Written_With_An_Omitted_Size()
    {
        var source = WrapC("var v = new double[] { 1.5 };");

        Assert.Equal(["A.cs:1: " + source], Scan(source));
    }

    [Fact]
    public void Architecture_Money_Layers_Floating_Point_Scan_Still_Fails_On_An_Unknown_Name_Inside_An_Array_With_An_Omitted_Size()
    {
        var source = WrapC("var v = new int[] { Bogus() };");

        Assert.Equal(["A.cs:1: çözülemedi: " + source], Scan(source));
    }

    [Theory]
    [InlineData("Twin.Simulation")]
    [InlineData("Twin.Domain")]
    [InlineData("Twin.Application")]
    public void Architecture_Money_Layers_Source_Has_No_Float_Or_Double(string project)
    {
        Assert.NotEmpty(RepoLayout.SourceFiles(project)); // an empty scan must not count as green

        // VERIFY G4: the files the scan was given include every file of this layer, not just the list of files on disk.
        Assert.Equal(
            RepoLayout.SourceFiles(project).Count(),
            LayerFiles.Value.Keys.Count(k => k.StartsWith(project + "/", StringComparison.Ordinal)));

        // The three layers are compiled together once (Application uses Domain and Simulation types); this row reports its own layer.
        var offences = LayerOffences.Value.Where(o => o.StartsWith(project + "/", StringComparison.Ordinal)).ToList();

        Assert.True(offences.Count == 0, $"float/double (or unresolved) in {project}: " + string.Join(" | ", offences));
    }

    // One compilation for all three money layers, shared by the three rows above (spec 0011, R-6). A file is named "layer/path".
    private static readonly Lazy<IReadOnlyDictionary<string, string>> LayerFiles = new(() =>
    {
        var files = new Dictionary<string, string>();
        foreach (var project in new[] { "Twin.Simulation", "Twin.Domain", "Twin.Application" })
        {
            foreach (var file in RepoLayout.SourceFiles(project))
            {
                files[project + "/" + Path.GetRelativePath(Path.Combine(RepoLayout.Root, "src", project), file).Replace('\\', '/')] = File.ReadAllText(file);
            }
        }

        return files;
    });

    private static readonly Lazy<IReadOnlyList<string>> LayerOffences = new(() => FloatingPointScan.Offences(LayerFiles.Value));

    private static string Describe(TestResult result) =>
        "Forbidden dependency in: " + string.Join(", ", result.FailingTypeNames ?? []);
}
