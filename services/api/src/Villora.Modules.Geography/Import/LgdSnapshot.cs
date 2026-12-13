using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Villora.Modules.Geography.Import;

public sealed record SnapshotState(string Code, int Version, string NameEn, string? NameLocal, string StateOrUt, string? Census2001, string? Census2011);

public sealed record SnapshotDistrict(string Code, int Version, string NameEn, string? NameLocal, string? Census2001, string? Census2011);

public sealed record SnapshotSubDistrict(string Code, int Version, string DistrictCode, string NameEn, string? NameLocal, string? Census2001, string? Census2011);

public sealed record SnapshotVillage(string Code, int Version, string SubDistrictCode, string NameEn, string? NameLocal, string Status, string? Census2001, string? Census2011);

public sealed record SnapshotLocalBody(string Code, int Version, string TypeCode, string TypeName, string NameEn, string? NameLocal, string? ParentCode);

public sealed record SnapshotCoverage(string VillageCode, string LocalBodyCode);

public sealed record SnapshotSource(string Role, string FileName, string Sha256, long Bytes, string ReportTitle, string? GeneratedAsDisplayed);

/// <summary>A blocking problem in a candidate snapshot. Row is the 1-based source row, or null for whole-file checks.</summary>
public sealed record SnapshotIssue(string Role, int? Row, string Field, string Code, string Detail);

/// <summary>
/// One fully parsed, cross-validated AP reference candidate built from the six LGD exports. Building it never
/// touches a database. If <see cref="Issues"/> is not empty the candidate must not be promoted.
/// </summary>
public sealed class LgdSnapshot
{
    public required string Scope { get; init; }

    public required string StateCode { get; init; }

    public required IReadOnlyList<SnapshotSource> Sources { get; init; }

    public required SnapshotState State { get; init; }

    public required IReadOnlyList<SnapshotDistrict> Districts { get; init; }

    public required IReadOnlyList<SnapshotSubDistrict> SubDistricts { get; init; }

    public required IReadOnlyList<SnapshotVillage> Villages { get; init; }

    public required IReadOnlyList<SnapshotLocalBody> LocalBodies { get; init; }

    public required IReadOnlyList<SnapshotCoverage> Coverage { get; init; }

    public required IReadOnlyList<SnapshotIssue> Issues { get; init; }

    /// <summary>Villages that appear in the mapping export only with a blank local body. Reported, never filled in.</summary>
    public required int VillagesWithoutLocalBody { get; init; }

    /// <summary>SHA-256 over adapter version, scope and ordered role → file checksums. Identifies the exact input.</summary>
    public string Fingerprint
    {
        get
        {
            var text = new StringBuilder(LgdReaders.AdapterVersion).Append('\n').Append(Scope).Append('\n');
            foreach (var s in Sources.OrderBy(s => s.Role, StringComparer.Ordinal))
            {
                text.Append(s.Role).Append('=').Append(s.Sha256).Append('\n');
            }

            return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString())));
        }
    }
}

/// <summary>Paths to the six exports. File names are used as provenance; contents are what is validated.</summary>
public sealed record LgdInputFiles(
    string StateRegister, string Districts, string SubDistricts, string Villages, string LocalBodies, string VillageGpMapping);

/// <summary>
/// Builds an <see cref="LgdSnapshot"/> for one state from the six exports. Every check here mirrors the read-only
/// validator; a failure becomes an issue rather than a silent skip, so a broken batch can never be half-imported.
/// </summary>
public static partial class LgdSnapshotBuilder
{
    private static readonly string[] StateHeader =
        ["S.No.", "State Code", "State Version", "State Name (In English)", "State Name (In Local)", "Census 2001 Code", "Census 2011 Code", "State or UT"];

    private static readonly string[] DistrictHeader =
        ["S. No.", "District Code", "District Version", "District Name", "District Name", "Census 2001 Code", "Census 2011 Code"];

    private static readonly string[] SubDistrictHeader =
        ["S.No.", "District code", "District Name", "Subdistrict Code", "Subdistrict Version", "Subdistrict Name", "Subdistrict Name", "Census 2001 Code", "Census 2011 Code"];

    private static readonly string[] VillageHeader =
        ["S.No.", "District Code", "District Name", "Sub-District Code", "Sub-District Name", "Village Code", "Village Version", "Village Name", "Village Name", "Village Status", "Census 2001 Code", "Census 2011 Code", "Remark"];

    private static readonly string[] LocalBodyHeader =
        ["S.No.", "Localbody Type Code", "Localbody Type Name", "Localbody Code", "Localbody Version", "Localbody Name", "Localbody Name", "Parent Localbody Code"];

    private static readonly string[] MappingHeader =
        ["S.No.", "District Code", "District Name", "District Census 2011 Code", "District Census 2001 Code", "Subdistrict Code", "Subdistrict Name", "Subdistrict Census 2011 Code", "Subdistrict Census 2001 Code", "Village Code", "Village Name", "Village Census 2011 Code", "Village Census 2001 Code", "Local Body Code", "Local Body Name"];

    /// <summary>Parent tier each PRI type must point to. Types not listed (the top tier) must have no parent.</summary>
    private static readonly Dictionary<string, string> ExpectedParentType = new() { ["3"] = "2", ["2"] = "1" };

    public static LgdSnapshot Build(LgdInputFiles files, string stateCode)
    {
        if (!Code().IsMatch(stateCode))
        {
            throw new ArgumentException("State code must be a positive integer string.", nameof(stateCode));
        }

        var issues = new List<SnapshotIssue>();
        var titleCode = Regex.Escape(stateCode);
        var sources = new List<SnapshotSource>();

        SourceTable Spreadsheet(string role, string path, int titleRow, int headerRow, int firstData, string titlePattern, string[] header)
        {
            using var stream = File.OpenRead(path);
            var table = LgdReaders.ReadSpreadsheetMl(stream, titleRow, headerRow, firstData, new Regex(titlePattern), header);
            sources.Add(Describe(role, path, table));
            return table;
        }

        SourceTable stateTable;
        using (var stream = File.OpenRead(files.StateRegister))
        {
            stateTable = LgdReaders.ReadStateRegisterXlsx(stream, StateHeader);
            sources.Add(Describe("state", files.StateRegister, stateTable));
        }

        var districtTable = Spreadsheet("district", files.Districts, 2, 4, 6, $@"^All Districts of .+\(State Code:{titleCode}\) State$", DistrictHeader);
        var subTable = Spreadsheet("subdistrict", files.SubDistricts, 2, 4, 6, $@"^All Subdistricts of .+\(State Code:{titleCode}\) State$", SubDistrictHeader);
        var villageTable = Spreadsheet("village", files.Villages, 2, 4, 6, $@"^All Villages of .+\(State code : {titleCode}\) State$", VillageHeader);
        var lbTable = Spreadsheet("local_body", files.LocalBodies, 2, 4, 6, $@"^PRI Local bodies of .+\(State Code:{titleCode}\) State$", LocalBodyHeader);
        var mapTable = Spreadsheet("village_gp_mapping", files.VillageGpMapping, 3, 5, 7, $@"^Village To Gram Panchayat Mapping Of .+\(State Code : {titleCode}\) State$", MappingHeader);

        // State: exactly one row for the requested code.
        var states = stateTable.Rows.Where(r => r[1] == stateCode).ToList();
        if (states.Count != 1)
        {
            issues.Add(new("state", null, "State Code", "state_not_unique", $"{states.Count} rows for state {stateCode}"));
        }

        UniqueCodes("state", stateTable.Rows, 1, "State Code", issues);
        var stateRow = states.FirstOrDefault();
        var state = stateRow is null
            ? new SnapshotState(stateCode, 0, "", null, "", null, null)
            : new SnapshotState(stateCode, Version("state", stateRow, 2, issues), Required("state", stateRow, 3, "State Name (In English)", issues),
                Optional(stateRow[4]), stateRow[7].Trim(), Optional(stateRow[5]), Optional(stateRow[6]));

        // Districts.
        var districts = new List<SnapshotDistrict>();
        foreach (var r in districtTable.Rows)
        {
            if (CheckCode("district", r, 1, "District Code", issues))
            {
                districts.Add(new(r[1], Version("district", r, 2, issues), Required("district", r, 3, "District Name", issues),
                    Optional(r[4]), Optional(r[5]), Optional(r[6])));
            }
        }

        var districtCodes = UniqueCodes("district", districtTable.Rows, 1, "District Code", issues);

        // Sub-districts → district.
        var subs = new List<SnapshotSubDistrict>();
        foreach (var r in subTable.Rows)
        {
            if (!CheckCode("subdistrict", r, 3, "Subdistrict Code", issues))
            {
                continue;
            }

            if (!districtCodes.Contains(r[1]))
            {
                issues.Add(new("subdistrict", r.Row, "District code", "missing_parent_district", r[1]));
            }

            subs.Add(new(r[3], Version("subdistrict", r, 4, issues), r[1], Required("subdistrict", r, 5, "Subdistrict Name", issues),
                Optional(r[6]), Optional(r[7]), Optional(r[8])));
        }

        var subCodes = UniqueCodes("subdistrict", subTable.Rows, 3, "Subdistrict Code", issues);
        var subDistrictOf = subs.GroupBy(s => s.Code).ToDictionary(g => g.Key, g => g.First().DistrictCode, StringComparer.Ordinal);

        // Villages → sub-district → district (the redundant district column must agree).
        var villages = new List<SnapshotVillage>();
        foreach (var r in villageTable.Rows)
        {
            if (!CheckCode("village", r, 5, "Village Code", issues))
            {
                continue;
            }

            if (!subCodes.Contains(r[3]))
            {
                issues.Add(new("village", r.Row, "Sub-District Code", "missing_parent_subdistrict", r[3]));
            }
            else if (subDistrictOf[r[3]] != r[1])
            {
                issues.Add(new("village", r.Row, "District Code", "ancestor_mismatch", $"village says {r[1]}, subdistrict {r[3]} is in {subDistrictOf[r[3]]}"));
            }

            villages.Add(new(r[5], Version("village", r, 6, issues), r[3], Required("village", r, 7, "Village Name", issues),
                Optional(r[8]), Required("village", r, 9, "Village Status", issues), Optional(r[10]), Optional(r[11])));
        }

        var villageCodes = UniqueCodes("village", villageTable.Rows, 5, "Village Code", issues);

        // PRI local bodies, with tier-consistent parents.
        var bodies = new List<SnapshotLocalBody>();
        foreach (var r in lbTable.Rows)
        {
            if (CheckCode("local_body", r, 3, "Localbody Code", issues))
            {
                bodies.Add(new(r[3], Version("local_body", r, 4, issues), Required("local_body", r, 1, "Localbody Type Code", issues),
                    Required("local_body", r, 2, "Localbody Type Name", issues), Required("local_body", r, 5, "Localbody Name", issues),
                    Optional(r[6]), Optional(r[7])));
            }
        }

        UniqueCodes("local_body", lbTable.Rows, 3, "Localbody Code", issues);
        var bodyType = bodies.GroupBy(b => b.Code).ToDictionary(g => g.Key, g => g.First().TypeCode, StringComparer.Ordinal);
        var rowOfBody = lbTable.Rows.Where(r => Code().IsMatch(r[3])).GroupBy(r => r[3]).ToDictionary(g => g.Key, g => g.First().Row, StringComparer.Ordinal);
        foreach (var b in bodies)
        {
            var row = rowOfBody[b.Code];
            if (ExpectedParentType.TryGetValue(b.TypeCode, out var expected))
            {
                if (b.ParentCode is null)
                {
                    issues.Add(new("local_body", row, "Parent Localbody Code", "missing_parent_local_body", b.Code));
                }
                else if (!bodyType.TryGetValue(b.ParentCode, out var parentType))
                {
                    issues.Add(new("local_body", row, "Parent Localbody Code", "parent_not_in_export", b.ParentCode));
                }
                else if (parentType != expected)
                {
                    issues.Add(new("local_body", row, "Parent Localbody Code", "parent_wrong_tier", $"{b.ParentCode} is type {parentType}"));
                }
            }
            else if (b.ParentCode is not null)
            {
                issues.Add(new("local_body", row, "Parent Localbody Code", "unexpected_parent_for_top_tier", b.ParentCode));
            }
        }

        // Village → GP mapping. Each edge must join to the village export and to a type-3 body.
        var villageByCode = villages.GroupBy(v => v.Code).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        var coverage = new HashSet<SnapshotCoverage>();
        var blankOnly = new HashSet<string>(StringComparer.Ordinal);
        var mappedVillages = new HashSet<string>(StringComparer.Ordinal);
        foreach (var r in mapTable.Rows)
        {
            var village = r[9].Trim();
            var body = r[13].Trim();
            if (!Code().IsMatch(village))
            {
                issues.Add(new("village_gp_mapping", r.Row, "Village Code", "non_canonical_code", village));
                continue;
            }

            if (!villageByCode.TryGetValue(village, out var v))
            {
                issues.Add(new("village_gp_mapping", r.Row, "Village Code", "village_not_in_village_export", village));
                continue;
            }

            if (r[5] != v.SubDistrictCode)
            {
                issues.Add(new("village_gp_mapping", r.Row, "Subdistrict Code", "ancestor_mismatch", $"mapping {r[5]}, village export {v.SubDistrictCode}"));
            }

            if (body.Length == 0)
            {
                if (r[14].Trim().Length > 0)
                {
                    issues.Add(new("village_gp_mapping", r.Row, "Local Body Code", "name_without_code", r[14]));
                }

                blankOnly.Add(village);
                continue;
            }

            if (!Code().IsMatch(body))
            {
                issues.Add(new("village_gp_mapping", r.Row, "Local Body Code", "non_canonical_code", body));
                continue;
            }

            if (!bodyType.TryGetValue(body, out var type))
            {
                issues.Add(new("village_gp_mapping", r.Row, "Local Body Code", "local_body_not_in_pri_export", body));
                continue;
            }

            if (type != "3")
            {
                issues.Add(new("village_gp_mapping", r.Row, "Local Body Code", "local_body_not_gram_panchayat", $"{body} is type {type}"));
                continue;
            }

            if (!coverage.Add(new SnapshotCoverage(village, body)))
            {
                issues.Add(new("village_gp_mapping", r.Row, "Local Body Code", "duplicate_mapping", $"village {village} -> {body}"));
            }

            mappedVillages.Add(village);
        }

        foreach (var v in blankOnly.Intersect(mappedVillages, StringComparer.Ordinal).Order(StringComparer.Ordinal))
        {
            issues.Add(new("village_gp_mapping", null, "Local Body Code", "village_has_blank_and_mapped_rows", v));
        }

        var inMapping = new HashSet<string>(mappedVillages.Concat(blankOnly), StringComparer.Ordinal);
        foreach (var v in villageCodes.Where(c => !inMapping.Contains(c)).Order(StringComparer.Ordinal))
        {
            issues.Add(new("village_gp_mapping", null, "Village Code", "village_absent_from_mapping", v));
        }

        return new LgdSnapshot
        {
            Scope = "IN-" + stateCode,
            StateCode = stateCode,
            Sources = sources,
            State = state,
            Districts = districts,
            SubDistricts = subs,
            Villages = villages,
            LocalBodies = bodies,
            Coverage = coverage.OrderBy(c => c.VillageCode, StringComparer.Ordinal).ThenBy(c => c.LocalBodyCode, StringComparer.Ordinal).ToList(),
            Issues = issues,
            VillagesWithoutLocalBody = blankOnly.Count,
        };
    }

    private static SnapshotSource Describe(string role, string path, SourceTable table)
    {
        using var stream = File.OpenRead(path);
        var hash = Convert.ToHexStringLower(SHA256.HashData(stream));
        return new SnapshotSource(role, Path.GetFileName(path), hash, new FileInfo(path).Length, table.ReportTitle, table.GeneratedAsDisplayed);
    }

    private static bool CheckCode(string role, SourceRow r, int column, string field, List<SnapshotIssue> issues)
    {
        var value = r[column];
        if (value.Trim().Length == 0)
        {
            issues.Add(new(role, r.Row, field, "missing_code", ""));
            return false;
        }

        if (!Code().IsMatch(value))
        {
            issues.Add(new(role, r.Row, field, "non_canonical_code", value));
            return false;
        }

        return true;
    }

    private static HashSet<string> UniqueCodes(string role, IReadOnlyList<SourceRow> rows, int column, string field, List<SnapshotIssue> issues)
    {
        var seen = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var r in rows)
        {
            var value = r[column];
            if (!Code().IsMatch(value))
            {
                continue;
            }

            if (!seen.TryAdd(value, r.Row))
            {
                issues.Add(new(role, r.Row, field, "duplicate_code", $"{value} first at row {seen[value]}"));
            }
        }

        return [.. seen.Keys];
    }

    private static int Version(string role, SourceRow r, int column, List<SnapshotIssue> issues)
    {
        if (Code().IsMatch(r[column]) && int.TryParse(r[column], NumberStyles.None, CultureInfo.InvariantCulture, out var version))
        {
            return version;
        }

        issues.Add(new(role, r.Row, "version", "non_canonical_version", r[column]));
        return 0;
    }

    private static string Required(string role, SourceRow r, int column, string field, List<SnapshotIssue> issues)
    {
        var value = r[column];
        if (value.Trim().Length == 0)
        {
            issues.Add(new(role, r.Row, field, "missing_value", ""));
        }

        return value;
    }

    /// <summary>Empty text becomes null. Non-empty text is kept exactly as published.</summary>
    private static string? Optional(string value) => value.Trim().Length == 0 ? null : value;

    /// <summary>A canonical LGD code: digits with no leading zero. Kept as text.</summary>
    [GeneratedRegex("^[1-9][0-9]*$", RegexOptions.None, 250)]
    private static partial Regex Code();
}
