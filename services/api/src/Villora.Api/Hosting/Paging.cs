using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Villora.Modules.Geography.Reading;

namespace Villora.Api.Hosting;

public sealed record PageInfo(bool HasMore, string? NextCursor);

/// <summary>The collection shape for every paged read: <c>{"items":[…],"page":{"hasMore":…,"nextCursor":…}}</c>.</summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, PageInfo Page);

/// <summary>
/// Opaque keyset cursors. A cursor is bound to a "binding" string (endpoint, filters, language and reference
/// version), expires, and carries an HMAC so that a changed or forged cursor is rejected rather than reinterpreted.
/// The key is random per process: after a restart old cursors are rejected and the client starts again at page one.
/// That is acceptable for the single-instance preview; several instances would need a shared key.
/// </summary>
public sealed class PageCursors(TimeProvider clock)
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(30);
    private const int MaxTokenLength = 1024;

    private readonly byte[] _key = RandomNumberGenerator.GetBytes(32);

    public string Create(string binding, Keyset position)
    {
        ArgumentNullException.ThrowIfNull(position);
        var payload = new CursorPayload(
            BindingHash(binding), position.Name, position.Id, clock.GetUtcNow().Add(Lifetime).ToUnixTimeSeconds());
        var body = JsonSerializer.SerializeToUtf8Bytes(payload);
        return Base64Url(body) + "." + Base64Url(HMACSHA256.HashData(_key, body));
    }

    /// <summary>Returns the position, or null if the cursor is malformed, tampered with, expired or for another query.</summary>
    public Keyset? TryRead(string token, string binding)
    {
        if (string.IsNullOrEmpty(token) || token.Length > MaxTokenLength)
        {
            return null;
        }

        var dot = token.IndexOf('.', StringComparison.Ordinal);
        if (dot <= 0
            || !TryFromBase64Url(token[..dot], out var body)
            || !TryFromBase64Url(token[(dot + 1)..], out var mac)
            || !CryptographicOperations.FixedTimeEquals(mac, HMACSHA256.HashData(_key, body)))
        {
            return null;
        }

        CursorPayload? payload;
        try
        {
            payload = JsonSerializer.Deserialize<CursorPayload>(body);
        }
        catch (JsonException)
        {
            return null;
        }

        if (payload is null
            || payload.B != BindingHash(binding)
            || payload.X < clock.GetUtcNow().ToUnixTimeSeconds()
            || payload.N is null)
        {
            return null;
        }

        return new Keyset(payload.N, payload.I);
    }

    private sealed record CursorPayload(string B, string N, Guid I, long X);

    private static string BindingHash(string binding) =>
        Base64Url(SHA256.HashData(Encoding.UTF8.GetBytes(binding))[..16]);

    private static string Base64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static bool TryFromBase64Url(string text, out byte[] bytes)
    {
        var padded = text.Replace('-', '+').Replace('_', '/');
        padded += (padded.Length % 4) switch { 2 => "==", 3 => "=", _ => string.Empty };
        bytes = new byte[padded.Length];
        if (Convert.TryFromBase64String(padded, bytes, out var written))
        {
            bytes = bytes[..written];
            return true;
        }

        bytes = [];
        return false;
    }
}
