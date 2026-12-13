namespace Villora.Modules.Geography.Import;

/// <summary>
/// Describes which scripts a label's letters use, for example "telugu", "latin" or "latin+telugu". This is evidence
/// about glyphs only: LGD's "In Local" column carries no language tag, so Telugu script is not proof of a reviewed
/// Telugu name, and Latin text in that column is not a Telugu name at all.
/// </summary>
public static class ScriptDetector
{
    public static string? Detect(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var kinds = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var ch in text)
        {
            if (!char.IsLetter(ch))
            {
                continue;
            }

            if (ch is >= '\u0C00' and <= '\u0C7F')
            {
                kinds.Add("telugu");
            }
            else if (ch <= '\u007F')
            {
                kinds.Add("latin");
            }
            else
            {
                kinds.Add("other");
            }
        }

        return kinds.Count == 0 ? "no-letters" : string.Join('+', kinds);
    }
}
