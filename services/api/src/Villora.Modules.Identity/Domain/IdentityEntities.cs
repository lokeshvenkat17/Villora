namespace Villora.Modules.Identity.Domain;

public static class UserStatus
{
    public const string Active = "active";
    public const string Disabled = "disabled";
}

/// <summary>A Villora account. The phone number is never stored here and is never the identity.</summary>
public sealed class User
{
    public Guid Id { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string Status { get; set; } = UserStatus.Active;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset StatusChangedAt { get; set; }
}

/// <summary>
/// Permission for one provider identity to sign in (the allowlist). Created by an operator, never by a sign-in.
/// The first successful sign-in claims it by creating the user.
/// </summary>
public sealed class Enrollment
{
    public Guid Id { get; set; }
    public string Issuer { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string EnrolledBy { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
    public Guid? UserId { get; set; }
}

/// <summary>Links an immutable provider identity <c>(issuer, subject)</c> to exactly one Villora user.</summary>
public sealed class ExternalIdentity
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Issuer { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
}

public static class SessionChannel
{
    public const string Native = "native";
    public const string Web = "web";
}

/// <summary>
/// One sign-in on one client (a refresh family). Only keyed hashes of the current access and refresh keys are
/// stored. Every signed-in request looks the access hash up here, so revoking the row ends access immediately.
/// </summary>
public sealed class Session
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Channel { get; set; } = string.Empty;
    public DateTimeOffset AuthenticatedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset LastRotatedAt { get; set; }
    public DateTimeOffset IdleExpiresAt { get; set; }
    public DateTimeOffset AbsoluteExpiresAt { get; set; }
    public byte[] AccessHash { get; set; } = [];
    public DateTimeOffset AccessExpiresAt { get; set; }
    public byte[] RefreshHash { get; set; } = [];
    public DateTimeOffset? RevokedAt { get; set; }
    public string? RevokedReason { get; set; }

    /// <summary>Optimistic concurrency: two rotations of the same session cannot both succeed.</summary>
    public long Version { get; set; }
}

/// <summary>A refresh key that has been used. Presenting it again means it was copied, so the session is revoked.</summary>
public sealed class SpentRefreshKey
{
    public byte[] Hash { get; set; } = [];
    public Guid SessionId { get; set; }
    public DateTimeOffset SpentAt { get; set; }
}
