using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace Villora.Api.Hosting;

/// <summary>
/// Per-client fixed-window limits for public reads. Clients are told apart by the connection's remote address.
/// Behind a reverse proxy that address is the proxy's, so all clients share one bucket until forwarded headers are
/// configured for the deployment host. Addresses are kept in memory only and never logged.
/// </summary>
public static class RateLimitingSetup
{
    public const string GeographyBrowse = "geography-browse";
    public const string GeographySearch = "geography-search";

    public const int GeographyBrowsePerMinute = 120;
    public const int GeographySearchPerMinute = 30;

    // Network-bucket limits for sign-in (per-number and per-challenge limits live in the provider).
    public const string AuthStart = "auth-start";
    public const string AuthExchange = "auth-exchange";
    public const string AuthRefresh = "auth-refresh";
    public const string CommerceWrite = "commerce";

    public static IServiceCollection AddVilloraRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = WriteRejectionAsync;
            options.AddPolicy(GeographyBrowse, http => PerClient(http, GeographyBrowsePerMinute));
            options.AddPolicy(GeographySearch, http => PerClient(http, GeographySearchPerMinute));
            options.AddPolicy(AuthStart, http => PerClient(http, 20, TimeSpan.FromHours(1)));
            options.AddPolicy(AuthExchange, http => PerClient(http, 30, TimeSpan.FromMinutes(15)));
            options.AddPolicy(AuthRefresh, http => PerClient(http, 60, TimeSpan.FromMinutes(1)));
            options.AddPolicy(CommerceWrite, http => PerClient(http, 120, TimeSpan.FromMinutes(1)));
        });
        return services;
    }

    private static RateLimitPartition<string> PerClient(HttpContext http, int permitsPerMinute) =>
        PerClient(http, permitsPerMinute, TimeSpan.FromMinutes(1));

    private static RateLimitPartition<string> PerClient(HttpContext http, int permits, TimeSpan window) =>
        RateLimitPartition.GetFixedWindowLimiter(
            http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permits,
                Window = window,
                QueueLimit = 0,
            });

    private static async ValueTask WriteRejectionAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var http = context.HttpContext;
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            http.Response.Headers.RetryAfter =
                Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
        }

        var problems = http.RequestServices.GetRequiredService<IProblemDetailsService>();
        await problems.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            ProblemDetails = { Status = StatusCodes.Status429TooManyRequests },
        });
    }
}
