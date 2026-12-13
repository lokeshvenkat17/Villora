using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Villora.Api.Logging;

namespace Villora.Api.Persistence;

/// <summary>
/// The controlled migration step: `dotnet run --project services/api/src/Villora.Api -- migrate`.
/// Migrations never run automatically at API startup (architecture.md, ADR 0002).
/// </summary>
public static class MigrationCommand
{
    public const string Name = "migrate";

    public static async Task<int> RunAsync(string[] args)
    {
        var builder = Host.CreateApplicationBuilder(args);
        builder.Logging.AddVilloraLogging();
        builder.Services.AddVilloraPersistence(builder.Configuration);

        if (!PersistenceSetup.HasConnectionString(builder.Configuration))
        {
            await Console.Error.WriteLineAsync(
                "Connection string 'Villora' is not configured. Set ConnectionStrings__Villora or use user-secrets.");
            return 2;
        }

        using var host = builder.Build();
        var logger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Villora.Migrations");
        try
        {
            using var scope = host.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<VilloraDbContext>();
            // On an empty database EF would otherwise log a failed query for the missing history table, which reads
            // like a real error to an operator. Creating it first is idempotent (CREATE TABLE IF NOT EXISTS).
            await db.GetService<IHistoryRepository>().CreateIfNotExistsAsync();
            var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();
            ApiLog.MigrationsPending(logger, pending.Count);
            await db.Database.MigrateAsync();
            ApiLog.MigrationsApplied(logger);
            return 0;
        }
        catch (Exception exception)
        {
            ApiLog.MigrationsFailed(logger, exception.GetType().Name);
            return 1;
        }
    }
}
