using Microsoft.EntityFrameworkCore;

namespace Villora.Api.Persistence;

/// <summary>
/// The single application DbContext and migration authority (ADR 0002). Modules contribute entity
/// configurations from their own assemblies; this class owns no entities directly.
/// </summary>
public sealed class VilloraDbContext(DbContextOptions<VilloraDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        foreach (var (_, assembly) in ModuleCatalog.Modules)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(assembly);
        }
    }
}
