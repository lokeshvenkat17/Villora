using System.IO.Compression;
using System.Security;
using System.Text;
using Villora.Modules.Geography.Import;

namespace Villora.Tests.Fixtures;

/// <summary>
/// Writes small, obviously fictional LGD-shaped exports in the exact layouts observed on 10 December 2026, so
/// importer tests never need real government data. Codes are invented and names are prefixed "Test".
/// Tests mutate the public lists, then call <see cref="Write"/>.
/// </summary>
public sealed class SyntheticLgd : IDisposable
{
    public const string StateCode = "28";

    public List<string[]> States { get; } =
    [
        // S.No., code, version, name en, name local, census 2001, census 2011, S/U
        ["1", "28", "2", "Test State", "TEST STATE", "28", "28", "S"],
        ["2", "36", "1", "Other Test State", "OTHER TEST STATE", "", "36", "S"],
    ];

    public List<string[]> Districts { get; } =
    [
        // S.No., code, version, name en, name local, census 2001, census 2011
        ["1", "9001", "1", "Test District A", "టెస్ట్ ఎ", "", "000"],
        ["2", "9002", "1", "Test District B", "TEST DISTRICT B", "", "000"],
    ];

    public List<string[]> SubDistricts { get; } =
    [
        // S.No., district code, district name, sub code, version, name en, name local, census 2001, census 2011
        ["1", "9001", "Test District A", "8001", "1", "Test Mandal One", "", "", "08001"],
        ["2", "9001", "Test District A", "8002", "1", "Test Mandal Two", "", "", "08002"],
        ["3", "9002", "Test District B", "8003", "1", "Test Mandal Three", "", "", "08003"],
    ];

    public List<string[]> Villages { get; } =
    [
        // S.No., district code, district name, sub code, sub name, village code, version, name en, name local, status, c2001, c2011, remark
        ["1", "9001", "Test District A", "8001", "Test Mandal One", "700001", "1", "Testpadu", "టెస్ట్‌పాడు", "Inhabitant", "", "700001", ""],
        ["2", "9001", "Test District A", "8001", "Test Mandal One", "700002", "1", "Testpadu", "", "Inhabitant", "", "700002", ""],
        ["3", "9001", "Test District A", "8002", "Test Mandal Two", "700003", "1", "Testapuram", "", "Un-Inhabitant", "", "000000", ""],
        ["4", "9002", "Test District B", "8003", "Test Mandal Three", "700004", "1", "Testnagar (Ct)", "", "Inhabitant", "", "700004", ""],
        ["5", "9002", "Test District B", "8003", "Test Mandal Three", "700005", "2", "Testvaram", "", "Inhabitant", "", "700005", ""],
    ];

    public List<string[]> LocalBodies { get; } =
    [
        // S.No., type code, type name, code, version, name en, name local, parent
        ["1", "1", "Zilla Parishad", "600001", "1", "Test ZP", "టెస్ట్ జెడ్పీ", ""],
        ["2", "2", "Mandal Panchayat", "8001", "1", "Test MP Alpha", "", "600001"],
        ["3", "3", "Grama Panchayat", "500001", "1", "Test GP One", "టెస్ట్ ఒకటి", "8001"],
        ["4", "3", "Grama Panchayat", "500002", "1", "Test GP Two", "Test GP Two", "8001"],
        ["5", "3", "Grama Panchayat", "500003", "1", "Test GP Three", "", "8001"],
    ];

    /// <summary>(village code, local body code or "" for the blank row).</summary>
    public List<(string Village, string LocalBody)> Mapping { get; } =
    [
        ("700001", "500001"),
        ("700002", "500001"),
        ("700002", "500002"),
        ("700003", "500002"),
        ("700004", ""),
        ("700005", "500003"),
    ];

    public string Directory { get; } = Path.Combine(Path.GetTempPath(), "villora-synthetic-lgd-" + Guid.NewGuid().ToString("N"));

    public LgdInputFiles Write()
    {
        System.IO.Directory.CreateDirectory(Directory);
        var files = new LgdInputFiles(
            Path.Combine(Directory, "All_Stateof_India_test.xlsx"),
            Path.Combine(Directory, "districtofSpecificState_test.xls"),
            Path.Combine(Directory, "subDistrictofSpecificState_test.xls"),
            Path.Combine(Directory, "villageofSpecificState_test.xls"),
            Path.Combine(Directory, "priLbSpecificState_test.xls"),
            Path.Combine(Directory, "villageGramPanchayatMapping_test.xls"));

        WriteStateXlsx(files.StateRegister);
        WriteSpreadsheetMl(files.Districts, "All Districts of Test State(State Code:28) State", leadingBlank: false,
            ["S. No.", "District Code", "District Version", "District Name", "District Name", "  Census 2001 Code", "Census 2011 Code"],
            ["", "", "", "(In English)", "(In Local)"], Districts);
        WriteSpreadsheetMl(files.SubDistricts, "All Subdistricts of Test State(State Code:28) State", leadingBlank: false,
            ["S.No.", "District code", "District Name", "Subdistrict Code", "Subdistrict Version", "Subdistrict Name  ", "Subdistrict Name ", "Census 2001 Code", "Census 2011 Code"],
            ["", "", "", "", "", "(In English)", "(In Local)"], SubDistricts);
        WriteSpreadsheetMl(files.Villages, "All Villages of Test State(State code : 28) State", leadingBlank: false,
            ["S.No.", "District Code", "District Name", "Sub-District Code", "Sub-District Name", "Village Code", "Village Version", "Village Name ", "Village Name", "Village Status", "Census 2001 Code", "Census 2011 Code", "Remark"],
            ["", "", "(In English)", "", "(In English)", "", "", "(In English)", "(In Local)"], Villages);
        WriteSpreadsheetMl(files.LocalBodies, "PRI Local bodies of Test State(State Code:28) State", leadingBlank: false,
            ["S.No.", "Localbody Type Code", "Localbody Type Name", "Localbody Code", "Localbody Version", "Localbody Name", "Localbody Name", "Parent Localbody Code"],
            ["", "", "", "", "", "(In English)", "(In Local)"], LocalBodies);

        // First row wins, so a test can introduce a duplicate village code without breaking the fixture.
        var villageRow = Villages.GroupBy(v => v[5]).ToDictionary(g => g.Key, g => g.First());
        var mappingRows = Mapping.Select((m, i) =>
        {
            var v = villageRow.TryGetValue(m.Village, out var row) ? row : ["", "9001", "Test District A", "8001", "Test Mandal One", m.Village, "1", "Unknown", "", "", "", "", ""];
            var lbName = LocalBodies.FirstOrDefault(b => b[3] == m.LocalBody)?[5] ?? "";
            return new[] { (i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture), v[1], v[2], "000", "", v[3], v[4], "0" + v[3], "", m.Village, v[7], v[11], "", m.LocalBody, lbName };
        }).ToList();
        WriteSpreadsheetMl(files.VillageGpMapping, "Village To Gram Panchayat Mapping Of Test State(State Code : 28) State", leadingBlank: true,
            ["S.No.", "District Code", "District Name", "District Census 2011 Code", "District Census 2001 Code", "Subdistrict Code", "Subdistrict Name", "Subdistrict Census 2011 Code", "Subdistrict Census 2001 Code", "Village Code", "Village Name", "Village Census 2011 Code", "Village Census 2001 Code", "Local Body Code", "Local Body Name"],
            ["", "", "(In English)", "", "", "", "(In English)", "", "", "", "(In English)", "", "", "", "(In English)"], mappingRows);
        return files;
    }

    public void Dispose()
    {
        if (System.IO.Directory.Exists(Directory))
        {
            System.IO.Directory.Delete(Directory, recursive: true);
        }
    }

    /// <summary>SpreadsheetML exactly as LGD lays it out: banner, (blank,) title, blank, header, qualifier, data, blank, footer.</summary>
    private static void WriteSpreadsheetMl(string path, string title, bool leadingBlank, string[] header, string[] qualifier, IEnumerable<string[]> rows)
    {
        var xml = new StringBuilder();
        xml.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<?mso-application progid=\"Excel.Sheet\"?>\n");
        xml.Append("<Workbook xmlns=\"urn:schemas-microsoft-com:office:spreadsheet\" xmlns:ss=\"urn:schemas-microsoft-com:office:spreadsheet\">");
        xml.Append("<Worksheet ss:Name=\"Report\"><Table>");
        Row(xml, ["Local Government Directory"]);
        if (leadingBlank)
        {
            Row(xml, [""]);
        }

        Row(xml, [title]);
        Row(xml, [""]);
        Row(xml, header);
        Row(xml, qualifier);
        foreach (var r in rows)
        {
            Row(xml, r);
        }

        Row(xml, [""]);
        Row(xml, ["Dec 10, 2026, 3:31 PM"]);
        xml.Append("</Table></Worksheet></Workbook>");
        File.WriteAllText(path, xml.ToString(), new UTF8Encoding(false));
    }

    private static void Row(StringBuilder xml, string[] cells)
    {
        xml.Append("<Row>");
        foreach (var c in cells)
        {
            xml.Append(c.Length == 0 ? "<Cell/>" : $"<Cell><Data ss:Type=\"String\">{SecurityElement.Escape(c)}</Data></Cell>");
        }

        xml.Append("</Row>");
    }

    /// <summary>OOXML register with numeric code cells ("28.0") and inline strings, as LGD's Apache POI export writes.</summary>
    private void WriteStateXlsx(string path)
    {
        File.Delete(path);
        using var zip = ZipFile.Open(path, ZipArchiveMode.Create);
        Entry(zip, "xl/workbook.xml", "<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><sheets><sheet name=\"allStateofIndia\" sheetId=\"1\"/></sheets></workbook>");
        Entry(zip, "docProps/core.xml", "<cp:coreProperties xmlns:cp=\"http://schemas.openxmlformats.org/package/2006/metadata/core-properties\" xmlns:dcterms=\"http://purl.org/dc/terms/\"><dcterms:created>2026-12-10T17:02:07Z</dcterms:created></cp:coreProperties>");
        var sheet = new StringBuilder("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><sheetData>");
        var numeric = new HashSet<int> { 0, 1, 2, 5, 6 };
        void XRow(int n, string[] cells, bool allText)
        {
            sheet.Append(System.Globalization.CultureInfo.InvariantCulture, $"<row r=\"{n}\">");
            for (var i = 0; i < cells.Length; i++)
            {
                var col = (char)('A' + i);
                if (cells[i].Length == 0)
                {
                    continue;
                }

                if (!allText && numeric.Contains(i))
                {
                    sheet.Append(System.Globalization.CultureInfo.InvariantCulture, $"<c r=\"{col}{n}\" t=\"n\"><v>{cells[i]}.0</v></c>");
                }
                else
                {
                    sheet.Append(System.Globalization.CultureInfo.InvariantCulture, $"<c r=\"{col}{n}\" t=\"inlineStr\"><is><t>{SecurityElement.Escape(cells[i])}</t></is></c>");
                }
            }

            sheet.Append("</row>");
        }

        XRow(1, ["All States Of India"], allText: true);
        XRow(2, ["S.No.", "State Code", "State Version", "State Name (In English)", "State Name (In Local)", "Census 2001 Code", "Census 2011 Code", "State or UT"], allText: true);
        for (var i = 0; i < States.Count; i++)
        {
            XRow(i + 3, States[i], allText: false);
        }

        sheet.Append("</sheetData></worksheet>");
        Entry(zip, "xl/worksheets/sheet1.xml", sheet.ToString());
    }

    private static void Entry(ZipArchive zip, string name, string content)
    {
        var entry = zip.CreateEntry(name);
        // Fixed timestamp: otherwise identical fixtures written seconds apart would hash differently.
        entry.LastWriteTime = new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero);
        using var stream = entry.Open();
        stream.Write(Encoding.UTF8.GetBytes(content));
    }
}
