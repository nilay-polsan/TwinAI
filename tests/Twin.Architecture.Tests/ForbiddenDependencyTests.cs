using System.Reflection;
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

    private static string Describe(TestResult result) =>
        "Forbidden dependency in: " + string.Join(", ", result.FailingTypeNames ?? []);
}
