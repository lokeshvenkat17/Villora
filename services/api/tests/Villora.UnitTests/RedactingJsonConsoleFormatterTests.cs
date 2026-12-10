using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Villora.Api.Logging;

namespace Villora.UnitTests;

public class RedactingJsonConsoleFormatterTests
{
    private static JsonDocument Format(
        IReadOnlyList<KeyValuePair<string, object?>> state,
        string message,
        Exception? exception = null,
        string? correlationId = null)
    {
        var scopes = new LoggerExternalScopeProvider();
        using var scope = correlationId is null
            ? null
            : scopes.Push(new Dictionary<string, object> { [RedactingJsonConsoleFormatter.CorrelationIdScopeKey] = correlationId });

        var entry = new LogEntry<IReadOnlyList<KeyValuePair<string, object?>>>(
            LogLevel.Warning, "Test.Category", new EventId(7, "TestEvent"), state, exception, (_, _) => message);

        using var writer = new StringWriter();
        new RedactingJsonConsoleFormatter().Write(entry, scopes, writer);
        return JsonDocument.Parse(writer.ToString());
    }

    [Fact]
    public void Writes_single_line_json_with_core_fields_and_correlation_id()
    {
        using var json = Format([new("Route", "/api/v1/health/live")], "hello", correlationId: "abc-123");
        var root = json.RootElement;

        Assert.Equal("Warning", root.GetProperty("level").GetString());
        Assert.Equal("Test.Category", root.GetProperty("category").GetString());
        Assert.Equal(7, root.GetProperty("eventId").GetInt32());
        Assert.Equal("abc-123", root.GetProperty("correlationId").GetString());
        Assert.Equal("/api/v1/health/live", root.GetProperty("properties").GetProperty("Route").GetString());
    }

    [Fact]
    public void Redacts_sensitive_properties_and_message_text()
    {
        using var json = Format(
            [new("PhoneNumber", "+919876543210"), new("{OriginalFormat}", "x {PhoneNumber}")],
            "user +91 98765 43210 signed in");
        var root = json.RootElement;

        Assert.Equal(SensitiveDataRedactor.Redacted, root.GetProperty("properties").GetProperty("PhoneNumber").GetString());
        Assert.False(root.GetProperty("properties").TryGetProperty("{OriginalFormat}", out _));
        Assert.DoesNotContain("98765", root.GetProperty("message").GetString());
    }

    [Fact]
    public void Exceptions_log_type_and_redacted_message_but_no_stack_trace()
    {
        using var json = Format([], "failed", new InvalidOperationException("token Bearer abc123 rejected"));
        var exception = json.RootElement.GetProperty("exception");

        Assert.Equal(typeof(InvalidOperationException).FullName, exception.GetProperty("type").GetString());
        Assert.DoesNotContain("abc123", exception.GetProperty("message").GetString());
        Assert.False(exception.TryGetProperty("stackTrace", out _));
    }
}
