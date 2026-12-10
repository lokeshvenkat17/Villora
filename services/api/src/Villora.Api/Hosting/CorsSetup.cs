using Microsoft.AspNetCore.Cors.Infrastructure;

namespace Villora.Api.Hosting;

public static class CorsSetup
{
    public const string PolicyName = "VilloraClients";
    public const string AllowedOriginsKey = "Cors:AllowedOrigins";

    /// <summary>
    /// Browser clients on another origin (the web demo, a later static host) need an explicit allowlist.
    /// With no origins configured no CORS headers are sent at all. A wildcard is refused at startup:
    /// it would let any website call the API from a visitor's browser.
    /// Methods are limited to what exists today; each slice that adds writes must extend them deliberately.
    /// The origins are read when options and the pipeline are built, after every configuration source has applied.
    /// </summary>
    public static IServiceCollection AddVilloraCors(this IServiceCollection services)
    {
        services.AddCors();
        services.AddOptions<CorsOptions>().Configure<IConfiguration>((options, configuration) =>
        {
            var origins = ReadOrigins(configuration);
            if (origins.Length == 0)
            {
                return;
            }

            options.AddPolicy(PolicyName, policy => policy
                .WithOrigins(origins)
                .WithMethods("GET")
                .WithHeaders("Accept-Language", "Content-Type", CorrelationId.HeaderName)
                .WithExposedHeaders(CorrelationId.HeaderName)
                .SetPreflightMaxAge(TimeSpan.FromMinutes(10)));
        });
        return services;
    }

    /// <summary>Validates the configuration (throwing on a bad entry) and enables CORS only if origins exist.</summary>
    public static IApplicationBuilder UseVilloraCors(this IApplicationBuilder app) =>
        ReadOrigins(app.ApplicationServices.GetRequiredService<IConfiguration>()).Length == 0
            ? app
            : app.UseCors(PolicyName);

    internal static string[] ReadOrigins(IConfiguration configuration) =>
        (configuration.GetSection(AllowedOriginsKey).Get<string[]>() ?? [])
        .Where(origin => !string.IsNullOrWhiteSpace(origin))
        .Select(Validate)
        .ToArray();

    /// <summary>An origin is scheme + host (+ port) only: no wildcard, path, query, or credentials.</summary>
    internal static string Validate(string origin)
    {
        var trimmed = origin.Trim();
        if (trimmed.Contains('*', StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"{AllowedOriginsKey} must list explicit origins; wildcards are not allowed.");
        }

        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            || uri.PathAndQuery != "/"
            || !string.IsNullOrEmpty(uri.UserInfo)
            || trimmed.EndsWith('/'))
        {
            throw new InvalidOperationException($"{AllowedOriginsKey} entries must look like https://host[:port] with no path.");
        }

        return trimmed;
    }
}
