using System.Text.RegularExpressions;

namespace Villora.Api.Hosting;

public static partial class CorrelationId
{
    public const string HeaderName = "X-Correlation-Id";
    private const string ItemKey = "Villora.CorrelationId";

    /// <summary>Accepts only short, header-safe identifiers so client input cannot inject log or header content.</summary>
    public static bool IsValid(string? value) => !string.IsNullOrEmpty(value) && ValidPattern().IsMatch(value);

    public static string Generate() => Guid.CreateVersion7().ToString("N");

    public static string Get(HttpContext context) =>
        context.Items.TryGetValue(ItemKey, out var value) && value is string id ? id : context.TraceIdentifier;

    internal static void Set(HttpContext context, string id) => context.Items[ItemKey] = id;

    [GeneratedRegex(@"^[A-Za-z0-9._\-]{1,64}$", RegexOptions.None, matchTimeoutMilliseconds: 250)]
    private static partial Regex ValidPattern();
}
