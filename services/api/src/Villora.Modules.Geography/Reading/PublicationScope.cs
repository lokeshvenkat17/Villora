namespace Villora.Modules.Geography.Reading;

/// <summary>
/// Which part of the stored reference the public reads may show. The database can hold a whole state while a
/// deployment publishes only named sub-districts (mandals). A sub-district is published with its villages and their
/// gram panchayat coverage; its district and state are shown only as the path to it. An empty list publishes nothing.
/// </summary>
public sealed class PublicationScope
{
    private readonly string[]? _subdistrictCodes;

    private PublicationScope(string[]? subdistrictCodes) => _subdistrictCodes = subdistrictCodes;

    /// <summary>Publishes the whole stored reference.</summary>
    public static PublicationScope Everything { get; } = new(null);

    /// <summary>Publishes only the sub-districts with these LGD codes.</summary>
    public static PublicationScope Subdistricts(IEnumerable<string> lgdCodes)
    {
        ArgumentNullException.ThrowIfNull(lgdCodes);
        return new PublicationScope(lgdCodes.Distinct(StringComparer.Ordinal).ToArray());
    }

    public bool IsEverything => _subdistrictCodes is null;

    public IReadOnlyList<string> SubdistrictCodes => _subdistrictCodes ?? [];

    // The array itself, so EF Core can send it as one parameter (= ANY(@codes) in PostgreSQL).
    internal string[] Codes => _subdistrictCodes ?? [];
}
