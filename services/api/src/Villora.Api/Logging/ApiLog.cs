namespace Villora.Api.Logging;

/// <summary>Source-generated log messages with stable event IDs. Arguments must never carry sensitive data.</summary>
internal static partial class ApiLog
{
    [LoggerMessage(EventId = 1001, EventName = "HttpRequestCompleted", Level = LogLevel.Information,
        Message = "HTTP {Method} {Route} responded {StatusCode} in {ElapsedMs} ms")]
    public static partial void HttpRequestCompleted(ILogger logger, string method, string route, int statusCode, double elapsedMs);

    [LoggerMessage(EventId = 2001, EventName = "MigrationsPending", Level = LogLevel.Information,
        Message = "Applying {Count} pending migration(s)")]
    public static partial void MigrationsPending(ILogger logger, int count);

    [LoggerMessage(EventId = 2002, EventName = "MigrationsApplied", Level = LogLevel.Information,
        Message = "Database is up to date")]
    public static partial void MigrationsApplied(ILogger logger);

    // Exception type only: provider messages can include host names or connection details.
    [LoggerMessage(EventId = 2003, EventName = "MigrationsFailed", Level = LogLevel.Error,
        Message = "Migration failed: {ExceptionType}")]
    public static partial void MigrationsFailed(ILogger logger, string exceptionType);
}
