using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Console;

namespace Villora.Api.Logging;

/// <summary>
/// Single-line JSON console formatter. Redacts message text and structured property values and never
/// writes stack traces, so exception details cannot leak data into logs.
/// </summary>
public sealed class RedactingJsonConsoleFormatter() : ConsoleFormatter(FormatterName)
{
    public const string FormatterName = "villora-json";
    public const string CorrelationIdScopeKey = "CorrelationId";

    public override void Write<TState>(
        in LogEntry<TState> logEntry,
        IExternalScopeProvider? scopeProvider,
        TextWriter textWriter)
    {
        var message = logEntry.Formatter?.Invoke(logEntry.State, logEntry.Exception);
        if (message is null && logEntry.Exception is null)
        {
            return;
        }

        using var buffer = new MemoryStream();
        using (var json = new Utf8JsonWriter(buffer))
        {
            json.WriteStartObject();
            json.WriteString("timestamp", DateTimeOffset.UtcNow);
            json.WriteString("level", logEntry.LogLevel.ToString());
            json.WriteString("category", logEntry.Category);
            json.WriteNumber("eventId", logEntry.EventId.Id);
            if (logEntry.EventId.Name is { } eventName)
            {
                json.WriteString("eventName", eventName);
            }

            json.WriteString("message", SensitiveDataRedactor.RedactText(message));

            var correlationId = FindCorrelationId(scopeProvider);
            if (correlationId is not null)
            {
                json.WriteString("correlationId", correlationId);
            }

            WriteProperties(json, logEntry.State);

            if (logEntry.Exception is { } exception)
            {
                json.WriteStartObject("exception");
                json.WriteString("type", exception.GetType().FullName);
                json.WriteString("message", SensitiveDataRedactor.RedactText(exception.Message));
                json.WriteEndObject();
            }

            json.WriteEndObject();
        }

        textWriter.WriteLine(System.Text.Encoding.UTF8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length));
    }

    private static void WriteProperties<TState>(Utf8JsonWriter json, TState state)
    {
        if (state is not IEnumerable<KeyValuePair<string, object?>> properties)
        {
            return;
        }

        var started = false;
        foreach (var (key, value) in properties)
        {
            if (key == "{OriginalFormat}")
            {
                continue;
            }

            if (!started)
            {
                json.WriteStartObject("properties");
                started = true;
            }

            var redacted = SensitiveDataRedactor.RedactValue(key, value);
            if (redacted is null)
            {
                json.WriteNull(key);
            }
            else
            {
                json.WriteString(key, redacted);
            }
        }

        if (started)
        {
            json.WriteEndObject();
        }
    }

    private static string? FindCorrelationId(IExternalScopeProvider? scopeProvider)
    {
        var holder = new Holder();
        scopeProvider?.ForEachScope(
            static (scope, state) =>
            {
                if (scope is IEnumerable<KeyValuePair<string, object>> pairs)
                {
                    foreach (var (key, value) in pairs)
                    {
                        if (key == CorrelationIdScopeKey && value is string id)
                        {
                            state.Value = id;
                        }
                    }
                }
            },
            holder);
        return holder.Value;
    }

    private sealed class Holder
    {
        public string? Value { get; set; }
    }
}
