using Npgsql;
using Testcontainers.PostgreSql;

namespace Villora.IntegrationTests.Support;

/// <summary>
/// A real PostgreSQL server for tests (never SQLite), handing out a fresh, uniquely named database per caller.
/// By default it starts a Testcontainers PostgreSQL 19 container. Set <see cref="ServerVariable"/> to a connection
/// string for an existing local server (for example Homebrew postgresql@19) to run without a container runtime;
/// the role needs CREATEDB, and the test databases are dropped afterwards. Without either, local runs skip, and in
/// CI (CI=true) a missing runtime is a failure so the check cannot be silently skipped.
/// </summary>
public sealed class TestPostgres : IAsyncDisposable
{
    public const string ServerVariable = "VILLORA_TEST_POSTGRES";
    public const string Image = "postgres:19-alpine";
    public const string SkipReason =
        "No PostgreSQL available. Start a container runtime, or set " + ServerVariable + " to a local server.";

    private readonly PostgreSqlContainer? _container;
    private readonly string _server;
    private readonly List<string> _databases = [];

    private TestPostgres(string server, PostgreSqlContainer? container)
    {
        _server = server;
        _container = container;
    }

    /// <summary>Returns null when no server is available locally.</summary>
    public static async Task<TestPostgres?> StartAsync(CancellationToken cancellationToken)
    {
        var external = Environment.GetEnvironmentVariable(ServerVariable);
        if (!string.IsNullOrWhiteSpace(external))
        {
            return new TestPostgres(external, container: null);
        }

        PostgreSqlContainer? container = null;
        try
        {
            container = new PostgreSqlBuilder(Image).Build();
            await container.StartAsync(cancellationToken);
            return new TestPostgres(container.GetConnectionString(), container);
        }
        catch (Exception) when (Environment.GetEnvironmentVariable("CI") != "true")
        {
            if (container is not null)
            {
                await container.DisposeAsync();
            }

            return null;
        }
    }

    /// <summary>Creates an empty database and returns its connection string.</summary>
    public async Task<string> CreateDatabaseAsync(CancellationToken cancellationToken)
    {
        var name = "villora_test_" + Guid.NewGuid().ToString("N");
        await using (var admin = new NpgsqlConnection(_server))
        {
            await admin.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand($"CREATE DATABASE {name}", admin);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        _databases.Add(name);
        return new NpgsqlConnectionStringBuilder(_server) { Database = name }.ConnectionString;
    }

    public async ValueTask DisposeAsync()
    {
        if (_container is not null)
        {
            await _container.DisposeAsync();
            return;
        }

        // An existing server outlives the tests, so remove what they created.
        NpgsqlConnection.ClearAllPools();
        await using var admin = new NpgsqlConnection(_server);
        await admin.OpenAsync();
        foreach (var name in _databases)
        {
            await using var command = new NpgsqlCommand($"DROP DATABASE IF EXISTS {name} WITH (FORCE)", admin);
            await command.ExecuteNonQueryAsync();
        }
    }
}
