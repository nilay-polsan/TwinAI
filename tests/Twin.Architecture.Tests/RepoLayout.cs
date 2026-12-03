using System.Xml.Linq;

namespace Twin.Architecture.Tests;

/// <summary>Locates the repository and reads project files for the dependency rules.</summary>
internal static class RepoLayout
{
    public static string Root { get; } = FindRoot();

    private static string FindRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "TwinAI.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("TwinAI.sln not found above the test output directory.");
    }

    public static string SrcProject(string name) => Path.Combine(Root, "src", name, name + ".csproj");

    public static IReadOnlyList<string> ProjectReferences(string csprojPath) =>
        XDocument.Load(csprojPath)
            .Descendants("ProjectReference")
            .Select(e => ProjectNameOf((string?)e.Attribute("Include") ?? string.Empty))
            .ToList();

    /// <summary>
    /// A Windows-style include such as "..\Twin.Domain\Twin.Domain.csproj" gives "Twin.Domain". The csproj files are written with Windows separators, and on
    /// Linux <see cref="Path.GetFileNameWithoutExtension(string)"/> does not split on a backslash (CI failed on that).
    /// </summary>
    public static string ProjectNameOf(string includePath) =>
        Path.GetFileNameWithoutExtension(includePath.Replace('\\', '/'));

    public static IReadOnlyList<string> PackageReferences(string csprojPath) =>
        XDocument.Load(csprojPath)
            .Descendants("PackageReference")
            .Select(e => (string?)e.Attribute("Include") ?? string.Empty)
            .ToList();

    public static IEnumerable<string> SourceFiles(string projectName) =>
        Directory.EnumerateFiles(Path.Combine(Root, "src", projectName), "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                        && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"));
}
