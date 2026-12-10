using System.Xml.Linq;
using Villora.Api.Persistence;

namespace Villora.ArchitectureTests;

public class ModuleBoundaryTests
{
    [Fact]
    public void Exactly_the_twelve_approved_modules_exist_as_projects_and_in_the_solution()
    {
        var onDisk = Directory.GetDirectories(RepoLayout.SourceDir, "Villora.Modules.*")
            .Select(d => Path.GetFileName(d)["Villora.Modules.".Length..])
            .Order()
            .ToList();
        Assert.Equal(RepoLayout.ApprovedModules.Order().ToList(), onDisk);

        var solution = XDocument.Load(Path.Combine(RepoLayout.ApiRoot, "Villora.slnx"));
        var projects = solution.Descendants("Project").Select(p => (string?)p.Attribute("Path") ?? "").ToList();
        foreach (var module in RepoLayout.ApprovedModules)
        {
            Assert.Contains(projects, p => p.Replace('\\', '/').EndsWith($"Villora.Modules.{module}.csproj", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void Module_catalog_lists_the_same_twelve_modules()
    {
        Assert.Equal(
            RepoLayout.ApprovedModules.Order().ToList(),
            ModuleCatalog.Modules.Select(m => m.Name).Order().ToList());
    }

    [Theory]
    [MemberData(nameof(Modules))]
    public void Modules_reference_only_the_shared_kernel(string module)
    {
        var references = RepoLayout.ProjectReferences(RepoLayout.ModuleProject(module));
        Assert.All(references, r => Assert.Equal("Villora.SharedKernel", r));
    }

    [Theory]
    [MemberData(nameof(Modules))]
    public void Modules_do_not_take_provider_or_web_host_dependencies_yet(string module)
    {
        var project = XDocument.Load(RepoLayout.ModuleProject(module));
        Assert.Empty(project.Descendants("FrameworkReference"));
        Assert.DoesNotContain(
            RepoLayout.PackageReferences(RepoLayout.ModuleProject(module)),
            p => p.StartsWith("Npgsql", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [MemberData(nameof(Modules))]
    public void Compiled_module_assemblies_do_not_reference_other_modules_or_the_api(string module)
    {
        var assembly = ModuleCatalog.Modules.Single(m => m.Name == module).Assembly;
        var self = assembly.GetName().Name;
        var offending = assembly.GetReferencedAssemblies()
            .Select(a => a.Name ?? "")
            .Where(n => n.StartsWith("Villora.", StringComparison.Ordinal) && n != "Villora.SharedKernel" && n != self)
            .ToList();
        Assert.Empty(offending);
    }

    [Theory]
    [MemberData(nameof(Modules))]
    public void Domain_code_does_not_use_infrastructure_or_other_module_namespaces(string module)
    {
        var domainDir = Path.Combine(RepoLayout.SourceDir, $"Villora.Modules.{module}", "Domain");
        if (!Directory.Exists(domainDir))
        {
            return;
        }

        string[] forbidden =
        [
            "using Microsoft.EntityFrameworkCore", "using Microsoft.AspNetCore", "using Npgsql",
            "using Amazon", "using Firebase", "using Villora.Api",
        ];
        foreach (var file in Directory.EnumerateFiles(domainDir, "*.cs", SearchOption.AllDirectories))
        {
            var text = File.ReadAllText(file);
            Assert.All(forbidden, f => Assert.DoesNotContain(f, text, StringComparison.Ordinal));
            foreach (var other in RepoLayout.ApprovedModules.Where(m => m != module))
            {
                Assert.DoesNotContain($"using Villora.Modules.{other}", text, StringComparison.Ordinal);
            }
        }
    }

    [Fact]
    public void Only_the_api_project_references_the_postgresql_provider()
    {
        foreach (var csproj in Directory.EnumerateFiles(RepoLayout.SourceDir, "*.csproj", SearchOption.AllDirectories))
        {
            var isApi = Path.GetFileName(csproj) == "Villora.Api.csproj";
            var hasProvider = RepoLayout.PackageReferences(csproj)
                .Any(p => p.StartsWith("Npgsql", StringComparison.OrdinalIgnoreCase));
            Assert.True(isApi || !hasProvider, $"{Path.GetFileName(csproj)} must not reference the PostgreSQL provider.");
        }
    }

    [Fact]
    public void The_api_is_the_only_project_that_references_every_module()
    {
        var apiReferences = RepoLayout.ProjectReferences(Path.Combine(RepoLayout.SourceDir, "Villora.Api", "Villora.Api.csproj"));
        foreach (var module in RepoLayout.ApprovedModules)
        {
            Assert.Contains($"Villora.Modules.{module}", apiReferences);
        }
    }

    [Fact]
    public void Only_one_db_context_exists_in_the_solution()
    {
        var contexts = typeof(VilloraDbContext).Assembly.GetTypes()
            .Where(t => typeof(Microsoft.EntityFrameworkCore.DbContext).IsAssignableFrom(t) && !t.IsAbstract)
            .ToList();
        Assert.Single(contexts);

        foreach (var (_, assembly) in ModuleCatalog.Modules)
        {
            Assert.DoesNotContain(
                assembly.GetTypes(),
                t => typeof(Microsoft.EntityFrameworkCore.DbContext).IsAssignableFrom(t));
        }
    }

    public static TheoryData<string> Modules() => new(RepoLayout.ApprovedModules);

    // Keeps the reflection-based checks honest: the module assemblies must actually be loaded types.
    [Fact]
    public void Module_markers_resolve_to_distinct_assemblies()
    {
        var assemblies = ModuleCatalog.Modules.Select(m => m.Assembly).Distinct().ToList();
        Assert.Equal(RepoLayout.ApprovedModules.Length, assemblies.Count);
        Assert.All(assemblies, a => Assert.StartsWith("Villora.Modules.", a.GetName().Name, StringComparison.Ordinal));
    }
}
