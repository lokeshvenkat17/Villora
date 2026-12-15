using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;

namespace Villora.Api.Identity;

/// <summary>A synthetic sign-in identity for local development. Values come from user-secrets, never from Git.</summary>
public sealed record LocalPersona(string Phone, string Code, string Subject);

public enum ChallengeStartOutcome
{
    Started,
    InvalidPhone,
    Throttled,
}

public sealed record ChallengeStart(ChallengeStartOutcome Outcome, string? ChallengeId, DateTimeOffset ExpiresAt, DateTimeOffset ResendAfter, TimeSpan RetryAfter);

public enum ChallengeVerifyOutcome
{
    Verified,
    Invalid,
    Throttled,
}

public sealed record ChallengeVerify(ChallengeVerifyOutcome Outcome, string? Proof, TimeSpan RetryAfter);

public sealed record ProofIdentity(string Issuer, string Subject, DateTimeOffset AuthenticatedAt);

/// <summary>
/// Local, in-memory stand-in for a managed OTP provider (Development only). It sends nothing and stores no codes:
/// it compares the entered code with a configured synthetic persona. Answers are the same for known and unknown
/// numbers. A successful verify returns a one-use proof that only <see cref="ConsumeProof"/> accepts, once.
/// </summary>
public sealed class LocalFakeSignIn(IReadOnlyList<LocalPersona> personas, TimeProvider clock)
{
    public const string Issuer = "urn:villora:local-fake";

    public static readonly TimeSpan ChallengeLifetime = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan ResendInterval = TimeSpan.FromMinutes(1);
    public static readonly TimeSpan ProofLifetime = TimeSpan.FromMinutes(2);
    public static readonly TimeSpan Cooldown = TimeSpan.FromMinutes(15);
    public const int StartsPerHour = 3;
    public const int AttemptsPerChallenge = 5;
    private const int MaxTracked = 10_000;

    private readonly byte[] _key = RandomNumberGenerator.GetBytes(32);
    private readonly ConcurrentDictionary<string, Challenge> _challenges = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, PhoneState> _phones = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, ProofIdentity> _proofs = new(StringComparer.Ordinal);
    private readonly Lock _gate = new();

    private sealed class Challenge
    {
        public required string PhoneKey { get; init; }
        public required string? Subject { get; init; }
        public required string? Code { get; init; }
        public required DateTimeOffset ExpiresAt { get; init; }
        public int Attempts { get; set; }
    }

    private sealed class PhoneState
    {
        public List<DateTimeOffset> Starts { get; } = [];
        public DateTimeOffset CooldownUntil { get; set; }
    }

    public ChallengeStart Start(string? phone)
    {
        if (!IndianMobileNumber.TryNormalize(phone, out var e164))
        {
            return new ChallengeStart(ChallengeStartOutcome.InvalidPhone, null, default, default, TimeSpan.Zero);
        }

        var now = clock.GetUtcNow();
        var phoneKey = Keyed("phone", e164);
        lock (_gate)
        {
            Prune(now);
            var state = _phones.GetOrAdd(phoneKey, _ => new PhoneState());
            state.Starts.RemoveAll(t => t <= now - TimeSpan.FromHours(1));
            if (state.CooldownUntil > now)
            {
                return Throttled(state.CooldownUntil - now);
            }

            if (state.Starts.Count > 0 && state.Starts[^1] > now - ResendInterval)
            {
                return Throttled(state.Starts[^1] + ResendInterval - now);
            }

            if (state.Starts.Count >= StartsPerHour)
            {
                return Throttled(state.Starts[0] + TimeSpan.FromHours(1) - now);
            }

            state.Starts.Add(now);
            var persona = personas.FirstOrDefault(p => p.Phone == e164);
            var id = Guid.CreateVersion7().ToString("N");
            _challenges[id] = new Challenge
            {
                PhoneKey = phoneKey,
                Subject = persona?.Subject,
                Code = persona?.Code,
                ExpiresAt = now + ChallengeLifetime,
            };
            return new ChallengeStart(ChallengeStartOutcome.Started, id, now + ChallengeLifetime, now + ResendInterval, TimeSpan.Zero);
        }
    }

    public ChallengeVerify Verify(string challengeId, string? code)
    {
        var now = clock.GetUtcNow();
        lock (_gate)
        {
            if (!_challenges.TryGetValue(challengeId, out var challenge) || challenge.ExpiresAt <= now)
            {
                return new ChallengeVerify(ChallengeVerifyOutcome.Invalid, null, TimeSpan.Zero);
            }

            if (_phones.TryGetValue(challenge.PhoneKey, out var state) && state.CooldownUntil > now)
            {
                return new ChallengeVerify(ChallengeVerifyOutcome.Throttled, null, state.CooldownUntil - now);
            }

            challenge.Attempts++;
            if (challenge.Subject is not null && challenge.Code is not null && FixedTimeEquals(challenge.Code, code ?? string.Empty))
            {
                _challenges.TryRemove(challengeId, out _);
                var proof = "vlp_" + Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
                _proofs[Keyed("proof", proof)] = new ProofIdentity(Issuer, challenge.Subject, now);
                return new ChallengeVerify(ChallengeVerifyOutcome.Verified, proof, TimeSpan.Zero);
            }

            if (challenge.Attempts >= AttemptsPerChallenge)
            {
                _challenges.TryRemove(challengeId, out _);
                _phones.GetOrAdd(challenge.PhoneKey, _ => new PhoneState()).CooldownUntil = now + Cooldown;
            }

            return new ChallengeVerify(ChallengeVerifyOutcome.Invalid, null, TimeSpan.Zero);
        }
    }

    /// <summary>Returns the identity for a proof exactly once, or null if unknown, used or expired.</summary>
    public ProofIdentity? ConsumeProof(string? proof)
    {
        if (string.IsNullOrEmpty(proof) || proof.Length > 128 || !_proofs.TryRemove(Keyed("proof", proof), out var identity))
        {
            return null;
        }

        return identity.AuthenticatedAt + ProofLifetime > clock.GetUtcNow() ? identity : null;
    }

    private static ChallengeStart Throttled(TimeSpan retryAfter) =>
        new(ChallengeStartOutcome.Throttled, null, default, default, retryAfter);

    // Bounded memory: drop expired challenges and proofs, and refuse to grow without limit.
    private void Prune(DateTimeOffset now)
    {
        foreach (var (id, c) in _challenges)
        {
            if (c.ExpiresAt <= now)
            {
                _challenges.TryRemove(id, out _);
            }
        }

        foreach (var (key, p) in _proofs)
        {
            if (p.AuthenticatedAt + ProofLifetime <= now)
            {
                _proofs.TryRemove(key, out _);
            }
        }

        if (_phones.Count > MaxTracked)
        {
            foreach (var (key, s) in _phones)
            {
                if (s.CooldownUntil <= now && s.Starts.All(t => t <= now - TimeSpan.FromHours(1)))
                {
                    _phones.TryRemove(key, out _);
                }
            }
        }
    }

    private string Keyed(string purpose, string value) =>
        Convert.ToHexString(HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes(purpose + ":" + value)));

    private static bool FixedTimeEquals(string expected, string actual) =>
        CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(expected)), SHA256.HashData(Encoding.UTF8.GetBytes(actual)));
}

/// <summary>Normalizes an Indian mobile number (national, 0-prefixed or +91 form) to E.164.</summary>
public static class IndianMobileNumber
{
    public static bool TryNormalize(string? input, out string e164)
    {
        e164 = string.Empty;
        if (string.IsNullOrWhiteSpace(input) || input.Length > 20)
        {
            return false;
        }

        var digits = new StringBuilder();
        foreach (var ch in input)
        {
            if (char.IsAsciiDigit(ch))
            {
                digits.Append(ch);
            }
            else if (ch is not (' ' or '-' or '+' or '(' or ')'))
            {
                return false;
            }
        }

        var d = digits.ToString();
        if (d.Length == 12 && d.StartsWith("91", StringComparison.Ordinal))
        {
            d = d[2..];
        }
        else if (d.Length == 11 && d.StartsWith('0'))
        {
            d = d[1..];
        }

        if (d.Length != 10 || d[0] is < '6' or > '9')
        {
            return false;
        }

        e164 = "+91" + d;
        return true;
    }
}
