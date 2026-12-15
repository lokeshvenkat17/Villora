using System.Xml.Linq;

namespace Villora.ArchitectureTests;

internal static class RepoLayout
{
    public static readonly string[] ApprovedModules =
    [
        "Identity", "Geography", "Community", "Announcements", "Events", "Directory",
        "Trust", "Moderation", "Media", "Notifications", "Administration", "Audit",
        // ADR 0009.
        "Commerce",
    ];

    public static string ApiRoot { get; } = FindUp("Villora.slnx");

    public static string RepoRoot { get; } = Path.GetFullPath(Path.Combine(ApiRoot, "..", ".."));

    public static string SourceDir => Path.Combine(ApiRoot, "src");

    public static string ModuleProject(string module) =>
        Path.Combine(SourceDir, $"Villora.Modules.{module}", $"Villora.Modules.{module}.csproj");

    public static IEnumerable<string> ModuleProjects() => ApprovedModules.Select(ModuleProject);

    public static string SharedKernelProject =>
        Path.Combine(SourceDir, "Villora.SharedKernel", "Villora.SharedKernel.csproj");

    public static IReadOnlyList<string> ProjectReferences(string csproj) =>
        XDocument.Load(csproj).Descendants("ProjectReference")
            .Select(e => Path.GetFileNameWithoutExtension(((string?)e.Attribute("Include") ?? "").Replace('\\', '/')))
            .ToList();

    public static IReadOnlyList<string> PackageReferences(string csproj) =>
        XDocument.Load(csproj).Descendants("PackageReference")
            .Select(e => (string?)e.Attribute("Include") ?? "")
            .ToList();

    private static string FindUp(string fileName)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, fileName)))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new InvalidOperationException($"Could not locate {fileName} above {AppContext.BaseDirectory}.");
    }
}
