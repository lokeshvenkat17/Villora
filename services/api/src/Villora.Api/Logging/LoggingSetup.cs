using Microsoft.Extensions.Logging.Console;

namespace Villora.Api.Logging;

public static class LoggingSetup
{
    public static ILoggingBuilder AddVilloraLogging(this ILoggingBuilder logging)
    {
        logging.ClearProviders();
        logging.AddConsole(options => options.FormatterName = RedactingJsonConsoleFormatter.FormatterName);
        logging.AddConsoleFormatter<RedactingJsonConsoleFormatter, ConsoleFormatterOptions>(
            options => options.IncludeScopes = true);
        return logging;
    }
}
