using System.Diagnostics;
using Villora.Api.Logging;

namespace Villora.Api.Hosting;

public static class HttpPipelineMiddleware
{
    /// <summary>Assigns a correlation ID, exposes it on the response, and adds it to the log scope.</summary>
    public static IApplicationBuilder UseCorrelationId(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            var supplied = context.Request.Headers[CorrelationId.HeaderName].ToString();
            var id = CorrelationId.IsValid(supplied) ? supplied : CorrelationId.Generate();
            CorrelationId.Set(context, id);
            context.Response.Headers[CorrelationId.HeaderName] = id;
            Activity.Current?.SetTag("villora.correlation_id", id);

            var logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("Villora.Api.Http");
            using (logger.BeginScope(new Dictionary<string, object>
            {
                [RedactingJsonConsoleFormatter.CorrelationIdScopeKey] = id,
            }))
            {
                await next(context);
            }
        });

    /// <summary>Conservative response headers for a JSON API. Endpoints that are safe to cache can override later.</summary>
    public static IApplicationBuilder UseApiResponseHeaders(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            context.Response.OnStarting(() =>
            {
                var headers = context.Response.Headers;
                headers["X-Content-Type-Options"] = "nosniff";
                headers["Referrer-Policy"] = "no-referrer";
                if (!headers.ContainsKey("Cache-Control"))
                {
                    headers["Cache-Control"] = "no-store";
                }

                return Task.CompletedTask;
            });
            await next(context);
        });

    /// <summary>
    /// Logs one line per request using the route template only. Raw paths, query strings, headers, bodies,
    /// and client addresses are never logged because they can carry identifiers, tokens, or personal data.
    /// </summary>
    public static IApplicationBuilder UseSafeRequestLogging(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            var logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("Villora.Api.Http");
            var started = Stopwatch.GetTimestamp();
            try
            {
                await next(context);
            }
            finally
            {
                var route = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText ?? "(unmatched)";
                var elapsedMs = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
                ApiLog.HttpRequestCompleted(logger, context.Request.Method, route, context.Response.StatusCode, elapsedMs);
            }
        });

    /// <summary>The shared pipeline prefix, used by the application and by tests that need the same behavior.</summary>
    public static IApplicationBuilder UseVilloraHttpPipeline(this IApplicationBuilder app) =>
        app.UseCorrelationId()
            .UseApiResponseHeaders()
            .UseSafeRequestLogging()
            .UseExceptionHandler()
            .UseStatusCodePages();
}
