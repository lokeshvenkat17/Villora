using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Villora.Api.Hosting;
using Villora.Api.Logging;
using Villora.Modules.Geography.Import;

namespace Villora.Api.Persistence;

/// <summary>
/// Operator command for the LGD reference import (task 1b). Like <c>migrate</c>, it runs instead of the web host.
/// <code>
/// dotnet run --project services/api/src/Villora.Api -- geo-import validate  &lt;inputs&gt;
/// dotnet run --project services/api/src/Villora.Api -- geo-import dry-run   &lt;inputs&gt;
/// dotnet run --project services/api/src/Villora.Api -- geo-import promote   &lt;inputs&gt; --expect-base &lt;id|none&gt;
///     --expect-fingerprint &lt;sha256&gt; --operator &lt;name&gt; --reason &lt;text&gt;
/// </code>
/// Inputs: <c>--state-code 28 --state-register F --districts F --subdistricts F --villages F --local-bodies F
/// --village-gp-mapping F</c>. Optional <c>--issues PATH</c> writes row-level problems as CSV (keep it under
/// <c>.local/</c>). <c>validate</c> never opens a database. <c>dry-run</c> applies the change inside a transaction
/// and rolls it back. Rollback to an earlier dataset is <c>promote</c> with the earlier files.
/// </summary>
public static class GeographyImportCommand
{
    public const string Name = "geo-import";

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    public static async Task<int> RunAsync(string[] args)
    {
        if (args.Length == 0 || args[0] is not ("validate" or "dry-run" or "promote"))
        {
            await Console.Error.WriteLineAsync("Usage: geo-import validate|dry-run|promote <options>. See GeographyImportCommand.cs.");
            return 2;
        }

        var mode = args[0];
        Dictionary<string, string> options;
        try
        {
            options = ParseOptions(args[1..]);
        }
        catch (ArgumentException e)
        {
            await Console.Error.WriteLineAsync(e.Message);
            return 2;
        }

        string[] required = ["state-code", "state-register", "districts", "subdistricts", "villages", "local-bodies", "village-gp-mapping"];
        if (mode == "promote")
        {
            required = [.. required, "expect-base", "expect-fingerprint", "operator", "reason"];
        }

        var missing = required.Where(r => !options.ContainsKey(r)).ToList();
        if (missing.Count > 0)
        {
            await Console.Error.WriteLineAsync("Missing option(s): --" + string.Join(", --", missing));
            return 2;
        }

        var files = new LgdInputFiles(
            options["state-register"], options["districts"], options["subdistricts"],
            options["villages"], options["local-bodies"], options["village-gp-mapping"]);
        foreach (var path in new[] { files.StateRegister, files.Districts, files.SubDistricts, files.Villages, files.LocalBodies, files.VillageGpMapping })
        {
            if (!File.Exists(path))
            {
                await Console.Error.WriteLineAsync($"Input file not found: {path}");
                return 2;
            }
        }

        LgdSnapshot snapshot;
        try
        {
            snapshot = LgdSnapshotBuilder.Build(files, options["state-code"]);
        }
        catch (Exception e) when (e is LgdFormatException or System.Xml.XmlException or InvalidDataException or ArgumentException)
        {
            await Console.Error.WriteLineAsync($"Input rejected: {e.Message}");
            return 1;
        }

        if (options.TryGetValue("issues", out var issuesPath))
        {
            await WriteIssuesAsync(issuesPath, snapshot.Issues);
        }

        var summary = new
        {
            mode,
            scope = snapshot.Scope,
            adapterVersion = LgdReaders.AdapterVersion,
            fingerprint = snapshot.Fingerprint,
            sources = snapshot.Sources,
            counts = new
            {
                districts = snapshot.Districts.Count,
                subdistricts = snapshot.SubDistricts.Count,
                villages = snapshot.Villages.Count,
                localBodies = snapshot.LocalBodies.GroupBy(b => b.TypeCode + ":" + b.TypeName).OrderBy(g => g.Key, StringComparer.Ordinal)
                    .ToDictionary(g => g.Key, g => g.Count()),
                coverageEdges = snapshot.Coverage.Count,
                villagesWithAtLeastOneGp = snapshot.Coverage.Select(c => c.VillageCode).Distinct().Count(),
                villagesWithoutLocalBody = snapshot.VillagesWithoutLocalBody,
            },
            blockingIssues = snapshot.Issues.GroupBy(i => $"{i.Role}:{i.Code}").OrderBy(g => g.Key, StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.Count()),
        };

        if (mode == "validate")
        {
            Console.WriteLine(JsonSerializer.Serialize(summary, Json));
            return snapshot.Issues.Count == 0 ? 0 : 1;
        }

        var builder = Host.CreateApplicationBuilder([]);
        builder.Logging.AddVilloraLogging();
        builder.Services.AddVilloraPersistence(builder.Configuration);
        if (!PersistenceSetup.HasConnectionString(builder.Configuration))
        {
            await Console.Error.WriteLineAsync("Connection string 'Villora' is not configured. Set ConnectionStrings__Villora or use user-secrets.");
            return 2;
        }

        using var host = builder.Build();
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<VilloraDbContext>();
        if ((await db.Database.GetPendingMigrationsAsync()).Any())
        {
            await Console.Error.WriteLineAsync("The database has pending migrations. Run the 'migrate' command first.");
            return 2;
        }

        Guid? expectedBase = null;
        if (mode == "promote" && options["expect-base"] != "none")
        {
            if (!Guid.TryParse(options["expect-base"], out var parsed))
            {
                await Console.Error.WriteLineAsync("--expect-base must be a revision ID or 'none'.");
                return 2;
            }

            expectedBase = parsed;
        }

        var request = new PromotionRequest(
            expectedBase,
            options.GetValueOrDefault("expect-fingerprint", snapshot.Fingerprint),
            options.GetValueOrDefault("operator", ""),
            options.GetValueOrDefault("reason", ""),
            CorrelationId.Generate());
        try
        {
            var result = await ReferencePromoter.PromoteAsync(db, snapshot, request, TimeProvider.System, dryRun: mode == "dry-run", CancellationToken.None);
            Console.WriteLine(JsonSerializer.Serialize(new { summary, result }, Json));
            return 0;
        }
        catch (PromotionRejectedException e)
        {
            Console.WriteLine(JsonSerializer.Serialize(new { summary, rejected = new { code = e.Code, message = e.Message } }, Json));
            return 1;
        }
    }

    internal static Dictionary<string, string> ParseOptions(string[] args)
    {
        var options = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var i = 0; i < args.Length; i++)
        {
            if (!args[i].StartsWith("--", StringComparison.Ordinal) || i + 1 >= args.Length)
            {
                throw new ArgumentException($"Expected '--name value', got '{args[i]}'.");
            }

            if (!options.TryAdd(args[i][2..], args[i + 1]))
            {
                throw new ArgumentException($"Option {args[i]} given twice.");
            }

            i++;
        }

        return options;
    }

    private static async Task WriteIssuesAsync(string path, IReadOnlyList<SnapshotIssue> issues)
    {
        var csv = new StringBuilder("role,sourceRow,field,code,detail\n");
        foreach (var i in issues)
        {
            csv.Append(CultureInfo.InvariantCulture, $"{Csv(i.Role)},{i.Row},{Csv(i.Field)},{Csv(i.Code)},{Csv(i.Detail)}\n");
        }

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        await File.WriteAllTextAsync(path, csv.ToString());
    }

    // Leading = + - @ are prefixed so a spreadsheet never evaluates source text as a formula.
    private static string Csv(string value)
    {
        var v = value.Length > 0 && value[0] is '=' or '+' or '-' or '@' ? "'" + value : value;
        return v.Contains(',', StringComparison.Ordinal) || v.Contains('"', StringComparison.Ordinal) || v.Contains('\n', StringComparison.Ordinal)
            ? "\"" + v.Replace("\"", "\"\"", StringComparison.Ordinal) + "\""
            : v;
    }
}
