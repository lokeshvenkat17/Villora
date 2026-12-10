using System.Text.Json;

namespace Villora.ArchitectureTests;

/// <summary>Admin and mobile never share server secrets or database code (testing-strategy.md).</summary>
public class ClientIsolationTests
{
    private static readonly string[] ForbiddenClientPackages =
    [
        "pg", "postgres", "postgres.js", "@neondatabase/serverless", "prisma", "@prisma/client",
        "drizzle-orm", "typeorm", "knex", "kysely", "sequelize", "mysql2", "mongodb", "firebase-admin",
        "@aws-sdk/client-s3",
    ];

    [Theory]
    [InlineData("apps/admin")]
    [InlineData("apps/mobile")]
    public void Client_apps_have_no_database_or_server_sdk_dependencies(string app)
    {
        var path = Path.Combine(RepoLayout.RepoRoot, app, "package.json");
        Assert.True(File.Exists(path), $"{app}/package.json is missing.");
        using var json = JsonDocument.Parse(File.ReadAllText(path));

        foreach (var section in new[] { "dependencies", "devDependencies", "optionalDependencies" })
        {
            if (json.RootElement.TryGetProperty(section, out var deps))
            {
                var names = deps.EnumerateObject().Select(p => p.Name).ToList();
                Assert.Empty(names.Intersect(ForbiddenClientPackages, StringComparer.OrdinalIgnoreCase));
            }
        }
    }

    [Fact]
    public void Admin_is_a_static_export_so_it_cannot_run_server_side_database_code()
    {
        var config = File.ReadAllText(Path.Combine(RepoLayout.RepoRoot, "apps", "admin", "next.config.ts"));
        Assert.Contains("output: 'export'", config, StringComparison.Ordinal);
    }

    [Fact]
    public void No_public_environment_variable_names_suggest_secrets()
    {
        foreach (var app in new[] { "apps/admin", "apps/mobile" })
        {
            var dir = Path.Combine(RepoLayout.RepoRoot, app);
            var files = Directory.EnumerateFiles(dir, "*.*", SearchOption.AllDirectories)
                .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}node_modules{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                    && !f.Contains($"{Path.DirectorySeparatorChar}.next{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                    && (f.EndsWith(".ts", StringComparison.Ordinal) || f.EndsWith(".tsx", StringComparison.Ordinal)
                        || f.EndsWith(".json", StringComparison.Ordinal) || f.EndsWith(".js", StringComparison.Ordinal)));
            foreach (var file in files)
            {
                var text = File.ReadAllText(file);
                foreach (var prefix in new[] { "NEXT_PUBLIC_", "EXPO_PUBLIC_" })
                {
                    foreach (var word in new[] { "SECRET", "PASSWORD", "PRIVATE_KEY", "SERVICE_KEY", "DATABASE_URL" })
                    {
                        Assert.DoesNotContain($"{prefix}{word}", text, StringComparison.Ordinal);
                    }
                }
            }
        }
    }
}
