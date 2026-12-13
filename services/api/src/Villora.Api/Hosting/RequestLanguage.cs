namespace Villora.Api.Hosting;

/// <summary>
/// Picks the UI language for display names from <c>Accept-Language</c>. It selects a display fallback only; it never
/// translates content or changes access.
/// </summary>
public static class RequestLanguage
{
    public const string Default = "en";

    // The launch UI languages. Add a language here when its interface resources exist.
    private static readonly string[] Supported = ["en", "te"];

    public static string Resolve(HttpRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var preferences = request.GetTypedHeaders().AcceptLanguage
            .Where(p => p.Quality is null or > 0)
            .OrderByDescending(p => p.Quality ?? 1); // Stable: equal weights keep header order.
        foreach (var preference in preferences)
        {
            var tag = preference.Value.Value;
            if (string.IsNullOrEmpty(tag))
            {
                continue;
            }

            var dash = tag.IndexOf('-', StringComparison.Ordinal);
            var primary = (dash < 0 ? tag : tag[..dash]).ToLowerInvariant();
            if (Supported.Contains(primary))
            {
                return primary;
            }
        }

        return Default;
    }
}
