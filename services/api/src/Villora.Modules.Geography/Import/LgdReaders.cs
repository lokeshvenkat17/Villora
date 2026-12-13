using System.IO.Compression;
using System.Text.RegularExpressions;
using System.Xml;

namespace Villora.Modules.Geography.Import;

/// <summary>One data row from an LGD report: 1-based source row number and cell text exactly as published.</summary>
public sealed record SourceRow(int Row, IReadOnlyList<string> Cells)
{
    public string this[int index] => index < Cells.Count ? Cells[index] : "";
}

/// <summary>A parsed LGD report: title, generation text and data rows. Header checks have already passed.</summary>
public sealed record SourceTable(string ReportTitle, string? GeneratedAsDisplayed, IReadOnlyList<SourceRow> Rows);

public sealed class LgdFormatException(string message) : Exception(message);

/// <summary>
/// Readers for the two formats LGD produced on 10 December 2026. Both keep every cell as text (codes are never
/// converted to numbers) and fail when the title or header differs from the profile, rather than guessing.
/// Mirrors <c>docs/operations/ap-geography/tools/validate_lgd_exports.py</c> adapter v2.
/// </summary>
public static partial class LgdReaders
{
    public const string AdapterVersion = "lgd-spreadsheetml-2003+ooxml/2";

    private const string SpreadsheetMl = "urn:schemas-microsoft-com:office:spreadsheet";
    private const string Ooxml = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

    /// <summary>
    /// Reads an XML Spreadsheet 2003 report (LGD's ".xls"). Rows before <paramref name="firstDataRow"/> are the
    /// banner, title and headers; blank rows and the single-cell footer timestamp are not data.
    /// </summary>
    public static SourceTable ReadSpreadsheetMl(
        Stream stream, int titleRow, int headerRow, int firstDataRow, Regex expectedTitle, IReadOnlyList<string> expectedHeader)
    {
        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            IgnoreComments = true,
            IgnoreWhitespace = true,
        };
        string? title = null;
        List<string>? header = null;
        string? footer = null;
        var rows = new List<SourceRow>();
        var rowNumber = 0;

        using var reader = XmlReader.Create(stream, settings);
        while (reader.Read())
        {
            if (reader.NodeType != XmlNodeType.Element || reader.LocalName != "Row" || reader.NamespaceURI != SpreadsheetMl)
            {
                continue;
            }

            rowNumber++;
            var cells = ReadSpreadsheetMlRow(reader);
            if (rowNumber == titleRow)
            {
                title = cells.Count > 0 ? cells[0] : "";
            }
            else if (rowNumber == headerRow)
            {
                header = cells.Select(c => c.Trim()).ToList();
            }
            else if (rowNumber < firstDataRow)
            {
                continue;
            }
            else if (cells.All(string.IsNullOrWhiteSpace))
            {
                continue;
            }
            else if (cells.Count(c => !string.IsNullOrWhiteSpace(c)) == 1 && !SerialNumber().IsMatch(cells[0]))
            {
                footer = cells[0];
            }
            else
            {
                rows.Add(new SourceRow(rowNumber, Pad(cells, expectedHeader.Count)));
            }
        }

        Verify(title, header, expectedTitle, expectedHeader);
        return new SourceTable(title!, footer, rows);
    }

    private static List<string> ReadSpreadsheetMlRow(XmlReader reader)
    {
        var cells = new List<string>();
        if (reader.IsEmptyElement)
        {
            return cells;
        }

        var depth = reader.Depth;
        while (reader.Read() && !(reader.NodeType == XmlNodeType.EndElement && reader.Depth == depth))
        {
            if (reader.NodeType != XmlNodeType.Element || reader.LocalName != "Cell")
            {
                continue;
            }

            var index = reader.GetAttribute("Index", SpreadsheetMl);
            if (index is not null)
            {
                var target = int.Parse(index, System.Globalization.CultureInfo.InvariantCulture) - 1;
                while (cells.Count < target)
                {
                    cells.Add("");
                }
            }

            var merge = int.Parse(reader.GetAttribute("MergeAcross", SpreadsheetMl) ?? "0", System.Globalization.CultureInfo.InvariantCulture);
            cells.Add(ReadCellText(reader));
            for (var i = 0; i < merge; i++)
            {
                cells.Add("");
            }
        }

        return cells;
    }

    private static string ReadCellText(XmlReader reader)
    {
        if (reader.IsEmptyElement)
        {
            return "";
        }

        var depth = reader.Depth;
        var text = "";
        while (reader.Read() && !(reader.NodeType == XmlNodeType.EndElement && reader.Depth == depth))
        {
            if (reader.NodeType == XmlNodeType.Element && reader.LocalName == "Data")
            {
                text = reader.CollectText();
            }
        }

        return text;
    }

    /// <summary>
    /// Reads the single-sheet OOXML "All States of India" register. Numeric cells arrive as "28.0"; text of the form
    /// "N.0" is read as "N". Any other numeric text fails, because it would mean the code cannot be read exactly.
    /// </summary>
    public static SourceTable ReadStateRegisterXlsx(Stream stream, IReadOnlyList<string> expectedHeader)
    {
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);
        var shared = new List<string>();
        if (zip.GetEntry("xl/sharedStrings.xml") is { } sharedEntry)
        {
            using var s = sharedEntry.Open();
            using var r = XmlReader.Create(s, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
            while (r.Read())
            {
                if (r.NodeType == XmlNodeType.Element && r.LocalName == "si")
                {
                    shared.Add(r.CollectText());
                }
            }
        }

        var sheet = zip.GetEntry("xl/worksheets/sheet1.xml") ?? throw new LgdFormatException("state register: worksheet missing");
        var created = ReadCreatedTimestamp(zip);
        var grid = new List<(int Row, List<string> Cells)>();
        using (var s = sheet.Open())
        using (var r = XmlReader.Create(s, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, IgnoreWhitespace = true }))
        {
            List<string>? current = null;
            var currentRow = 0;
            while (r.Read())
            {
                if (r.NodeType == XmlNodeType.Element && r.LocalName == "row" && r.NamespaceURI == Ooxml)
                {
                    currentRow = int.Parse(r.GetAttribute("r")!, System.Globalization.CultureInfo.InvariantCulture);
                    current = [];
                    grid.Add((currentRow, current));
                    if (r.IsEmptyElement)
                    {
                        current = null;
                    }
                }
                else if (r.NodeType == XmlNodeType.Element && r.LocalName == "c" && current is not null)
                {
                    var column = ColumnIndex(r.GetAttribute("r")!);
                    var type = r.GetAttribute("t");
                    var text = ReadOoxmlCell(r);
                    if (type == "s")
                    {
                        text = shared[int.Parse(text, System.Globalization.CultureInfo.InvariantCulture)];
                    }
                    else if (type is null or "n" && text.Length > 0)
                    {
                        var m = IntegralNumber().Match(text);
                        text = m.Success
                            ? m.Groups[1].Value
                            : throw new LgdFormatException($"state register row {currentRow}: numeric cell '{text}' is not an integer");
                    }

                    while (current.Count < column - 1)
                    {
                        current.Add("");
                    }

                    current.Add(text);
                }
            }
        }

        if (grid.Count < 2)
        {
            throw new LgdFormatException("state register: no header");
        }

        var title = grid[0].Cells.FirstOrDefault() ?? "";
        var header = grid[1].Cells.Select(c => c.Trim()).ToList();
        Verify(title, header, new Regex("^All States Of India$"), expectedHeader);
        var rows = grid.Skip(2)
            .Where(g => g.Cells.Any(c => !string.IsNullOrWhiteSpace(c)))
            .Select(g => new SourceRow(g.Row, Pad(g.Cells, expectedHeader.Count)))
            .ToList();
        return new SourceTable(title, created, rows);
    }

    private static string ReadOoxmlCell(XmlReader r)
    {
        if (r.IsEmptyElement)
        {
            return "";
        }

        var depth = r.Depth;
        var text = "";
        while (r.Read() && !(r.NodeType == XmlNodeType.EndElement && r.Depth == depth))
        {
            if (r.NodeType == XmlNodeType.Element && r.LocalName is "v" or "t")
            {
                text += r.CollectText();
            }
        }

        return text;
    }

    private static string? ReadCreatedTimestamp(ZipArchive zip)
    {
        if (zip.GetEntry("docProps/core.xml") is not { } core)
        {
            return null;
        }

        using var s = core.Open();
        using var r = XmlReader.Create(s, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
        while (r.Read())
        {
            if (r.NodeType == XmlNodeType.Element && r.LocalName == "created")
            {
                return r.CollectText();
            }
        }

        return null;
    }

    private static int ColumnIndex(string reference)
    {
        var index = 0;
        foreach (var ch in reference)
        {
            if (ch is < 'A' or > 'Z')
            {
                break;
            }

            index = (index * 26) + (ch - 'A' + 1);
        }

        return index;
    }

    /// <summary>
    /// Concatenates all text inside the current element (like Python's <c>itertext</c>) and leaves the reader on
    /// that element's end tag, so callers' loops continue correctly.
    /// </summary>
    private static string CollectText(this XmlReader r)
    {
        var depth = r.Depth;
        var text = new System.Text.StringBuilder();
        if (r.IsEmptyElement)
        {
            return "";
        }

        while (r.Read() && !(r.NodeType == XmlNodeType.EndElement && r.Depth == depth))
        {
            if (r.NodeType is XmlNodeType.Text or XmlNodeType.SignificantWhitespace)
            {
                text.Append(r.Value);
            }
        }

        return text.ToString();
    }

    private static List<string> Pad(List<string> cells, int width)
    {
        var copy = cells.Take(width).ToList();
        while (copy.Count < width)
        {
            copy.Add("");
        }

        return copy;
    }

    private static void Verify(string? title, List<string>? header, Regex expectedTitle, IReadOnlyList<string> expectedHeader)
    {
        if (title is null || !expectedTitle.IsMatch(title))
        {
            throw new LgdFormatException($"unexpected report title '{title}'");
        }

        if (header is null || header.Count < expectedHeader.Count || !header.Take(expectedHeader.Count).SequenceEqual(expectedHeader))
        {
            throw new LgdFormatException($"unexpected header [{string.Join(" | ", header ?? [])}]");
        }
    }

    [GeneratedRegex(@"^[0-9]+(\.0)?$", RegexOptions.None, 250)]
    private static partial Regex SerialNumber();

    [GeneratedRegex(@"^([0-9]+)\.0$", RegexOptions.None, 250)]
    private static partial Regex IntegralNumber();
}
