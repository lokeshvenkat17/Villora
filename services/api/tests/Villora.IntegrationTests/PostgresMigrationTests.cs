using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using Villora.Api.Persistence;

namespace Villora.IntegrationTests;

/// <summary>
/// Real PostgreSQL (never SQLite). Needs a container runtime. Locally the tests skip when none is
/// available; in CI (CI=true) a missing runtime is a failure so the check cannot be silently skipped.
/// </summary>
public class PostgresMigrationTests : IAsyncLifetime
{
    private PostgreSqlContainer? _postgres;

    public async ValueTask InitializeAsync()
    {
        PostgreSqlContainer? container = null;
        try
        {
            container = new PostgreSqlBuilder("postgres:17-alpine").Build();
            await container.StartAsync(TestContext.Current.CancellationToken);
            _postgres = container;
        }
        catch (Exception) when (Environment.GetEnvironmentVariable("CI") != "true")
        {
            if (container is not null)
            {
                await container.DisposeAsync();
            }

            _postgres = null;
        }
    }

    public async ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        if (_postgres is not null)
        {
            await _postgres.DisposeAsync();
        }
    }

    [Fact]
    public async Task Migration_authority_applies_to_empty_database_and_readiness_turns_green()
    {
        if (_postgres is null)
        {
            Assert.Skip("No container runtime available. Start Docker (or a compatible runtime) to run this test.");
        }

        var connectionString = _postgres.GetConnectionString();
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, config) =>
                config.AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Villora"] = connectionString })));

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<VilloraDbContext>();
            await db.Database.MigrateAsync(TestContext.Current.CancellationToken);
            Assert.Empty(await db.Database.GetPendingMigrationsAsync(TestContext.Current.CancellationToken));
        }

        using var client = factory.CreateClient();
        var response = await client.GetAsync("/api/v1/health/ready", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
