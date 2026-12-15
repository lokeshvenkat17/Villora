namespace Villora.Modules.Audit.Domain;

/// <summary>
/// An append-only record of a security-relevant action: who acted, on what, why, when, and the correlation ID.
/// The application only inserts these rows. Never store tokens, codes, phone numbers or other secrets here.
/// </summary>
public sealed class SecurityEvent
{
    public Guid Id { get; set; }
    public DateTimeOffset OccurredAt { get; set; }
    public string Action { get; set; } = string.Empty;
    public string ActorKind { get; set; } = string.Empty;
    public string? ActorId { get; set; }
    public string TargetType { get; set; } = string.Empty;
    public string? TargetId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string CorrelationId { get; set; } = string.Empty;
}
