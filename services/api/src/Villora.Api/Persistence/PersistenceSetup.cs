using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Villora.Api.Persistence;

public static class PersistenceSetup
{
    public const string ConnectionStringName = "Villora";

    public static bool HasConnectionString(IConfiguration configuration) =>
        !string.IsNullOrWhiteSpace(configuration.GetConnectionString(ConnectionStringName));

    /// <summary>
    /// Registers the DbContext. The connection string is read when a context is created, so the process can
    /// start (and report "not ready") without one. Sensitive data logging stays off.
    /// </summary>
    public static IServiceCollection AddVilloraPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<VilloraDbContext>(options =>
        {
            var connectionString = configuration.GetConnectionString(ConnectionStringName);
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    $"Connection string '{ConnectionStringName}' is not configured.");
            }

            options.UseNpgsql(
                connectionString,
                npgsql => npgsql.MigrationsAssembly(typeof(VilloraDbContext).Assembly.GetName().Name));
            options.EnableSensitiveDataLogging(false);
            // Modules without tables yet are expected; each slice adds its own configurations.
            options.ConfigureWarnings(w => w.Ignore(CoreEventId.NoEntityTypeConfigurationsWarning));
        });
        return services;
    }
}
