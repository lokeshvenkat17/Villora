using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Villora.Modules.Identity.Domain;

namespace Villora.Modules.Identity.Application;

/// <summary>A security event for the append-only audit log. Never carries tokens, codes or phone numbers.</summary>
public sealed record SecurityEventInput(
    string Action, string ActorKind, string? ActorId, string TargetType, string? TargetId, string Reason, string CorrelationId);

/// <summary>Adds an audit record to the same unit of work, so it commits or rolls back with the change.</summary>
public interface ISecurityEventRecorder
{
    void Record(DbContext db, SecurityEventInput securityEvent);
}

public sealed record SessionLifetimes(TimeSpan Access, TimeSpan Idle, TimeSpan Absolute)
{
    public static SessionLifetimes Resident { get; } =
        new(TimeSpan.FromMinutes(10), TimeSpan.FromDays(7), TimeSpan.FromDays(30));
}

/// <summary>Keyed hashing for session keys: the database never sees a usable key.</summary>
public sealed class TokenHasher(byte[] key)
{
    public byte[] Hash(string purpose, string token) =>
        HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(purpose + ":" + token));
}

/// <summary>The signed-in caller, resolved from a live session on every request.</summary>
public sealed record SessionActor(Guid UserId, Guid SessionId, string DisplayName, string Channel, DateTimeOffset AuthenticatedAt);

/// <summary>Newly issued keys. Return them to the client once; they are never stored or logged.</summary>
public sealed record IssuedKeys(
    Guid UserId, Guid SessionId, string AccessKey, DateTimeOffset AccessExpiresAt, string RefreshKey, DateTimeOffset RefreshExpiresAt);

public enum StartOutcome
{
    Started,
    NotEnrolled,
    Disabled,
}

public sealed record StartResult(StartOutcome Outcome, IssuedKeys? Keys);

/// <summary>
/// Opaque server-side sessions (ADR 0008). Access and refresh keys are random 256-bit values; only keyed hashes are
/// stored. Every request resolves the access hash, so revocation is immediate. Refresh rotates both keys
/// atomically; presenting a refresh key that was already used revokes the whole session.
/// </summary>
public sealed class SessionService(TimeProvider clock, TokenHasher hasher, ISecurityEventRecorder audit, SessionLifetimes lifetimes)
{
    private const string AccessPurpose = "access";
    private const string RefreshPurpose = "refresh";
    private const string AccessPrefix = "vla_";
    private const string RefreshPrefix = "vlr_";

    /// <summary>
    /// Signs an enrolled provider identity in. Creates the user on the first sign-in only; concurrent first
    /// sign-ins converge on one user through the unique (issuer, subject) index.
    /// </summary>
    public async Task<StartResult> StartAsync(
        DbContext db, string issuer, string subject, DateTimeOffset authenticatedAt, string channel, string correlationId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);
        var enrollment = await db.Set<Enrollment>()
            .SingleOrDefaultAsync(e => e.Issuer == issuer && e.Subject == subject && e.RevokedAt == null, cancellationToken);
        if (enrollment is null)
        {
            return new StartResult(StartOutcome.NotEnrolled, null);
        }

        var user = await FindOrCreateUserAsync(db, enrollment, correlationId, cancellationToken);
        if (user.Status != UserStatus.Active)
        {
            return new StartResult(StartOutcome.Disabled, null);
        }

        var now = clock.GetUtcNow();
        var access = NewKey(AccessPrefix);
        var refresh = NewKey(RefreshPrefix);
        var session = new Session
        {
            Id = Guid.CreateVersion7(),
            UserId = user.Id,
            Channel = channel,
            AuthenticatedAt = authenticatedAt,
            CreatedAt = now,
            LastRotatedAt = now,
            AbsoluteExpiresAt = now + lifetimes.Absolute,
            AccessHash = hasher.Hash(AccessPurpose, access),
            RefreshHash = hasher.Hash(RefreshPurpose, refresh),
            Version = 1,
        };
        session.IdleExpiresAt = Min(now + lifetimes.Idle, session.AbsoluteExpiresAt);
        session.AccessExpiresAt = Min(now + lifetimes.Access, session.AbsoluteExpiresAt);
        db.Add(session);
        audit.Record(db, new SecurityEventInput(
            "session.started", "user", user.Id.ToString(), "session", session.Id.ToString(), channel, correlationId));
        await db.SaveChangesAsync(cancellationToken);
        return new StartResult(StartOutcome.Started, Keys(session, access, refresh));
    }

    /// <summary>Resolves a presented access key to a live session of an active user, or null.</summary>
    public async Task<SessionActor?> AuthenticateAsync(DbContext db, string accessKey, string channel, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);
        if (!accessKey.StartsWith(AccessPrefix, StringComparison.Ordinal))
        {
            return null;
        }

        var hash = hasher.Hash(AccessPurpose, accessKey);
        var now = clock.GetUtcNow();
        return await (
                from s in db.Set<Session>().AsNoTracking()
                join u in db.Set<User>().AsNoTracking() on s.UserId equals u.Id
                where s.AccessHash == hash
                    && s.Channel == channel
                    && s.RevokedAt == null
                    && s.AccessExpiresAt > now
                    && s.IdleExpiresAt > now
                    && s.AbsoluteExpiresAt > now
                    && u.Status == UserStatus.Active
                select new SessionActor(u.Id, s.Id, u.DisplayName, s.Channel, s.AuthenticatedAt))
            .SingleOrDefaultAsync(cancellationToken);
    }

    /// <summary>Rotates both keys, or returns null. A reused refresh key revokes its session.</summary>
    public async Task<IssuedKeys?> RefreshAsync(
        DbContext db, string refreshKey, string channel, string correlationId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);
        if (!refreshKey.StartsWith(RefreshPrefix, StringComparison.Ordinal))
        {
            return null;
        }

        var hash = hasher.Hash(RefreshPurpose, refreshKey);
        var now = clock.GetUtcNow();
        var session = await db.Set<Session>().SingleOrDefaultAsync(s => s.RefreshHash == hash, cancellationToken);
        if (session is null)
        {
            await RevokeOnReuseAsync(db, hash, correlationId, cancellationToken);
            return null;
        }

        var active = await db.Set<User>().AnyAsync(u => u.Id == session.UserId && u.Status == UserStatus.Active, cancellationToken);
        if (!active
            || session.Channel != channel
            || session.RevokedAt is not null
            || session.IdleExpiresAt <= now
            || session.AbsoluteExpiresAt <= now)
        {
            return null;
        }

        var access = NewKey(AccessPrefix);
        var refresh = NewKey(RefreshPrefix);
        db.Add(new SpentRefreshKey { Hash = session.RefreshHash, SessionId = session.Id, SpentAt = now });
        session.AccessHash = hasher.Hash(AccessPurpose, access);
        session.RefreshHash = hasher.Hash(RefreshPurpose, refresh);
        session.LastRotatedAt = now;
        session.IdleExpiresAt = Min(now + lifetimes.Idle, session.AbsoluteExpiresAt);
        session.AccessExpiresAt = Min(now + lifetimes.Access, session.AbsoluteExpiresAt);
        session.Version++;
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // A concurrent refresh of the same key won; this one must not issue a second pair.
            db.ChangeTracker.Clear();
            return null;
        }

        return Keys(session, access, refresh);
    }

    public async Task RevokeAsync(DbContext db, Guid sessionId, string reason, string correlationId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);
        var session = await db.Set<Session>().SingleOrDefaultAsync(s => s.Id == sessionId && s.RevokedAt == null, cancellationToken);
        if (session is null)
        {
            return;
        }

        Revoke(session, reason);
        audit.Record(db, new SecurityEventInput(
            "session.revoked", "user", session.UserId.ToString(), "session", session.Id.ToString(), reason, correlationId));
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Revokes every live session of the user. Does not save; the caller commits with its own change.</summary>
    public async Task<int> RevokeAllAsync(DbContext db, Guid userId, string reason, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);
        var sessions = await db.Set<Session>().Where(s => s.UserId == userId && s.RevokedAt == null).ToListAsync(cancellationToken);
        foreach (var session in sessions)
        {
            Revoke(session, reason);
        }

        return sessions.Count;
    }

    private async Task<User> FindOrCreateUserAsync(DbContext db, Enrollment enrollment, string correlationId, CancellationToken cancellationToken)
    {
        var existing = await UserForAsync(db, enrollment, cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        var now = clock.GetUtcNow();
        var user = new User
        {
            Id = Guid.CreateVersion7(),
            DisplayName = enrollment.DisplayName,
            Status = UserStatus.Active,
            CreatedAt = now,
            StatusChangedAt = now,
        };
        db.Add(user);
        db.Add(new ExternalIdentity
        {
            Id = Guid.CreateVersion7(),
            UserId = user.Id,
            Issuer = enrollment.Issuer,
            Subject = enrollment.Subject,
            CreatedAt = now,
        });
        enrollment.UserId = user.Id;
        audit.Record(db, new SecurityEventInput(
            "user.created", "system", null, "user", user.Id.ToString(), "first sign-in of an enrolled identity", correlationId));
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return user;
        }
        catch (DbUpdateException)
        {
            // Another first sign-in for the same identity committed first. Use its user.
            db.ChangeTracker.Clear();
            return await UserForAsync(db, enrollment, cancellationToken)
                ?? throw new InvalidOperationException("Identity creation conflicted but no identity was found.");
        }
    }

    private static Task<User?> UserForAsync(DbContext db, Enrollment enrollment, CancellationToken cancellationToken) =>
        (from i in db.Set<ExternalIdentity>()
         join u in db.Set<User>() on i.UserId equals u.Id
         where i.Issuer == enrollment.Issuer && i.Subject == enrollment.Subject
         select u).SingleOrDefaultAsync(cancellationToken);

    private async Task RevokeOnReuseAsync(DbContext db, byte[] hash, string correlationId, CancellationToken cancellationToken)
    {
        var spent = await db.Set<SpentRefreshKey>().SingleOrDefaultAsync(k => k.Hash == hash, cancellationToken);
        if (spent is null)
        {
            return;
        }

        var session = await db.Set<Session>().SingleAsync(s => s.Id == spent.SessionId, cancellationToken);
        if (session.RevokedAt is not null)
        {
            return;
        }

        Revoke(session, "refresh_reuse");
        audit.Record(db, new SecurityEventInput(
            "session.refresh_reuse", "system", null, "session", session.Id.ToString(), "a used refresh key was presented again", correlationId));
        await db.SaveChangesAsync(cancellationToken);
    }

    private void Revoke(Session session, string reason)
    {
        session.RevokedAt = clock.GetUtcNow();
        session.RevokedReason = reason;
        session.Version++;
    }

    private static IssuedKeys Keys(Session s, string access, string refresh) =>
        new(s.UserId, s.Id, access, s.AccessExpiresAt, refresh, s.IdleExpiresAt);

    private static string NewKey(string prefix) =>
        prefix + Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static DateTimeOffset Min(DateTimeOffset a, DateTimeOffset b) => a < b ? a : b;
}
