using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Villora.Api.Persistence;
using Villora.IntegrationTests.Support;

namespace Villora.IntegrationTests;

/// <summary>
/// Real PostgreSQL (never SQLite) in a fresh database. See <see cref="TestPostgres"/> for how the server is chosen
/// and when the test skips.
/// </summary>
public sealed class PostgresMigrationTests : IAsyncLifetime
{
    private TestPostgres? _postgres;

    public async ValueTask InitializeAsync() =>
        _postgres = await TestPostgres.StartAsync(TestContext.Current.CancellationToken);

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
            Assert.Skip(TestPostgres.SkipReason);
        }

        var connectionString = await _postgres.CreateDatabaseAsync(TestContext.Current.CancellationToken);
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
