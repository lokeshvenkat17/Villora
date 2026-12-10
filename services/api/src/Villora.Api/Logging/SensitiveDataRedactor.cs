using System.Text.RegularExpressions;

namespace Villora.Api.Logging;

/// <summary>
/// Defense-in-depth redaction for log output. Callers must still avoid passing sensitive values to
/// loggers; this catches mistakes by key name and by well-known value shapes. It is not a guarantee.
/// </summary>
public static partial class SensitiveDataRedactor
{
    public const string Redacted = "[REDACTED]";

    private static readonly string[] SensitiveKeyFragments =
    [
        "phone", "mobile", "otp", "token", "secret", "password", "passwd", "authorization", "cookie",
        "apikey", "api_key", "signature", "signedurl", "credential", "connectionstring", "bearer",
        "evidence", "address", "privatekey", "sessionid",
    ];

    public static bool IsSensitiveKey(string key)
    {
        foreach (var fragment in SensitiveKeyFragments)
        {
            if (key.Contains(fragment, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Redacts known sensitive value shapes inside free text.</summary>
    public static string RedactText(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        var result = BearerPattern().Replace(text, "Bearer " + Redacted);
        result = JwtPattern().Replace(result, "[REDACTED_JWT]");
        result = UrlQueryPattern().Replace(result, "$1?[REDACTED_QUERY]");
        result = InternationalPhonePattern().Replace(result, "[REDACTED_PHONE]");
        result = IndianMobilePattern().Replace(result, "[REDACTED_PHONE]");
        result = Ipv4Pattern().Replace(result, "$1.0");
        return result;
    }

    /// <summary>Redacts a structured property value according to its key and shape.</summary>
    public static string? RedactValue(string key, object? value)
    {
        if (value is null)
        {
            return null;
        }

        if (IsSensitiveKey(key))
        {
            return Redacted;
        }

        return RedactText(Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture));
    }

    [GeneratedRegex(@"\bBearer\s+[A-Za-z0-9\-._~+/]+=*", RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 250)]
    private static partial Regex BearerPattern();

    [GeneratedRegex(@"\beyJ[A-Za-z0-9_-]{5,}\.[A-Za-z0-9_-]{5,}\.[A-Za-z0-9_-]*", RegexOptions.None, matchTimeoutMilliseconds: 250)]
    private static partial Regex JwtPattern();

    [GeneratedRegex(@"(https?://[^\s?""'#]+)\?[^\s""'#]+", RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 250)]
    private static partial Regex UrlQueryPattern();

    [GeneratedRegex(@"\+\d{1,3}[\s\-]?\(?\d[\d\s\-()]{6,14}\d", RegexOptions.None, matchTimeoutMilliseconds: 250)]
    private static partial Regex InternationalPhonePattern();

    [GeneratedRegex(@"(?<!\d)[6-9]\d{4}[\s\-]?\d{5}(?!\d)", RegexOptions.None, matchTimeoutMilliseconds: 250)]
    private static partial Regex IndianMobilePattern();

    [GeneratedRegex(@"\b(\d{1,3}\.\d{1,3}\.\d{1,3})\.\d{1,3}\b", RegexOptions.None, matchTimeoutMilliseconds: 250)]
    private static partial Regex Ipv4Pattern();
}
