using System.Xml.Linq;
using Villora.SharedKernel.Results;

namespace Villora.ArchitectureTests;

/// <summary>
/// The shared kernel may contain only IDs, time, result/error primitives, actor context, pagination, and
/// domain-event contracts (docs/phase-0/architecture.md). It is not a "Common" project.
/// </summary>
public class SharedKernelAllowListTests
{
    private static readonly string[] AllowedNamespaces =
    [
        "Villora.SharedKernel.Ids",
        "Villora.SharedKernel.Time",
        "Villora.SharedKernel.Results",
        "Villora.SharedKernel.Actors",
        "Villora.SharedKernel.Pagination",
        "Villora.SharedKernel.Events",
    ];

    [Fact]
    public void Types_live_only_in_allow_listed_namespaces()
    {
        var types = typeof(DomainError).Assembly.GetTypes()
            .Where(t => !t.Name.StartsWith('<'))
            .ToList();
        Assert.NotEmpty(types);
        Assert.All(types, t => Assert.Contains(t.Namespace, AllowedNamespaces));
    }

    [Fact]
    public void Shared_kernel_has_no_project_package_or_framework_references()
    {
        var project = XDocument.Load(RepoLayout.SharedKernelProject);
        Assert.Empty(RepoLayout.ProjectReferences(RepoLayout.SharedKernelProject));
        Assert.Empty(RepoLayout.PackageReferences(RepoLayout.SharedKernelProject));
        Assert.Empty(project.Descendants("FrameworkReference"));
    }

    [Fact]
    public void Shared_kernel_has_no_catch_all_namespace()
    {
        var folders = Directory.GetDirectories(Path.GetDirectoryName(RepoLayout.SharedKernelProject)!)
            .Select(Path.GetFileName)
            .Where(n => n is not "bin" and not "obj")
            .ToList();
        Assert.DoesNotContain(folders, f => string.Equals(f, "Common", StringComparison.OrdinalIgnoreCase)
            || string.Equals(f, "Helpers", StringComparison.OrdinalIgnoreCase)
            || string.Equals(f, "Utilities", StringComparison.OrdinalIgnoreCase));
    }
}
