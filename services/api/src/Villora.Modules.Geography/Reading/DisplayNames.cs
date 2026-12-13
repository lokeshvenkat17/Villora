using System.Globalization;
using System.Text;

namespace Villora.Modules.Geography.Reading;

public sealed record DisplayName(string Name, string Language, bool UsedFallback);

/// <summary>
/// Chooses the name to show for a requested UI language. LGD publishes an English name for every entity and an
/// untagged "In Local" name. The local name is used only when every letter is in the script of the requested
/// language; otherwise the English name is shown and marked as a fallback. Nothing is transliterated or invented.
/// </summary>
public static class DisplayNames
{
    public const string English = "en";

    // Which script detected by the importer counts as a name in which language. Extend per supported language.
    private static readonly Dictionary<string, string> ScriptLanguages = new(StringComparer.Ordinal)
    {
        ["telugu"] = "te",
    };

    public static DisplayName Choose(string nameEn, string? nameLocal, string? nameLocalScript, string language)
    {
        if (language == English)
        {
            return new DisplayName(nameEn, English, UsedFallback: false);
        }

        if (nameLocal is not null
            && nameLocalScript is not null
            && ScriptLanguages.TryGetValue(nameLocalScript, out var localLanguage)
            && localLanguage == language)
        {
            return new DisplayName(nameLocal, language, UsedFallback: false);
        }

        return new DisplayName(nameEn, English, UsedFallback: true);
    }
}

/// <summary>The term a state uses for its sub-districts, as a localization key.</summary>
public static class SubdistrictTerms
{
    public const string Default = "subdistrict";

    // Keyed by LGD state code. Andhra Pradesh (28) calls its sub-districts mandals.
    private static readonly Dictionary<string, string> ByStateCode = new(StringComparer.Ordinal)
    {
        ["28"] = "mandal",
    };

    public static string ForState(string stateCode) =>
        ByStateCode.TryGetValue(stateCode, out var term) ? term : Default;
}

/// <summary>Normalizes free-text village search input.</summary>
public static class SearchText
{
    public const int MinLength = 2;
    public const int MaxLength = 80;

    // Zero-width non-joiner and joiner change how Indic text is rendered, not what it says. Keyboards differ in
    // whether they insert them, so search ignores them in both the query and the stored names.
    public const string ZeroWidthNonJoiner = "\u200C";
    public const string ZeroWidthJoiner = "\u200D";

    /// <summary>
    /// NFC-normalizes, removes zero-width (non-)joiners, trims and collapses runs of whitespace into single spaces.
    /// </summary>
    public static string Normalize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var normalized = text.Normalize(NormalizationForm.FormC);
        var builder = new StringBuilder(normalized.Length);
        var pendingSpace = false;
        foreach (var ch in normalized)
        {
            if (ch is '\u200C' or '\u200D')
            {
                continue;
            }

            if (char.IsWhiteSpace(ch))
            {
                pendingSpace = builder.Length > 0;
                continue;
            }

            if (pendingSpace)
            {
                builder.Append(' ');
                pendingSpace = false;
            }

            builder.Append(ch);
        }

        return builder.ToString();
    }

    /// <summary>
    /// Length in user-perceived characters, so a Telugu syllable written with a vowel sign counts once.
    /// </summary>
    public static int Length(string normalized) => new StringInfo(normalized).LengthInTextElements;

    /// <summary>A case-insensitive SQL LIKE "contains" pattern with %, _ and the escape character escaped.</summary>
    public static string ContainsPattern(string normalized)
    {
        var builder = new StringBuilder(normalized.Length + 2);
        builder.Append('%');
        foreach (var ch in normalized.ToLowerInvariant())
        {
            if (ch is '%' or '_' or EscapeCharacter)
            {
                builder.Append(EscapeCharacter);
            }

            builder.Append(ch);
        }

        builder.Append('%');
        return builder.ToString();
    }

    public const char EscapeCharacter = '\\';
}
