using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Villora.Api.Persistence;

/// <summary>
/// Used only by `dotnet ef` tooling. Reads ConnectionStrings__Villora from the environment. The fallback
/// has no credentials and is enough for commands that do not connect (for example `migrations add`).
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<VilloraDbContext>
{
    public VilloraDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__Villora")
            ?? "Host=localhost;Port=5432;Database=villora_design_time";

        var options = new DbContextOptionsBuilder<VilloraDbContext>()
            .UseNpgsql(
                connectionString,
                npgsql => npgsql.MigrationsAssembly(typeof(VilloraDbContext).Assembly.GetName().Name))
            .Options;
        return new VilloraDbContext(options);
    }
}
