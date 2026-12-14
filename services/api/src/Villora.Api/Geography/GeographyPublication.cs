using Villora.Modules.Geography.Reading;

namespace Villora.Api.Geography;

/// <summary>
/// Reads which part of the geography reference the public API publishes:
/// <c>Geography:Publication:SubdistrictCodes</c> lists LGD sub-district (mandal) codes, and
/// <c>Geography:Publication:All = true</c> publishes everything stored (local development only).
/// With neither, nothing is published. An invalid code stops startup rather than silently publishing less.
/// </summary>
public static class GeographyPublication
{
    public const string SectionKey = "Geography:Publication";
    private const int MaxCodeLength = 16;

    public static IServiceCollection AddGeographyPublication(this IServiceCollection services) =>
        // Read when first resolved, after every configuration source (including test overrides) has applied.
        services.AddSingleton(sp => Read(sp.GetRequiredService<IConfiguration>()));

    public static PublicationScope Read(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var section = configuration.GetSection(SectionKey);
        if (section.GetValue<bool>("All"))
        {
            return PublicationScope.Everything;
        }

        var codes = section.GetSection("SubdistrictCodes").Get<string[]>() ?? [];
        if (codes.Any(c => c.Length is 0 or > MaxCodeLength || !c.All(char.IsAsciiDigit)))
        {
            throw new InvalidOperationException(
                $"{SectionKey}:SubdistrictCodes must contain only LGD sub-district codes (digits).");
        }

        return PublicationScope.Subdistricts(codes);
    }
}
