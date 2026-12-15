using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Villora.Api.Persistence;
using Villora.Modules.Audit.Domain;
using Villora.Modules.Identity.Application;

namespace Villora.Api.Identity;

/// <summary>
/// Wires sign-in. Configuration:
/// <list type="bullet">
/// <item><c>Identity:TokenHashKey</c>: base64, at least 32 bytes, from user-secrets or the host's secret store.
/// Required outside Development; in Development a random per-process key is used when absent (sessions then end
/// when the API restarts).</item>
/// <item><c>Identity:LocalFake:Enabled</c> and <c>Identity:LocalFake:Personas:{n}:Phone|Code|Subject</c>: the local
/// fake provider. Startup fails if it is enabled outside Development.</item>
/// </list>
/// </summary>
public static class IdentitySetup
{
    public const string TokenHashKeyKey = "Identity:TokenHashKey";
    public const string LocalFakeSection = "Identity:LocalFake";

    public static IServiceCollection AddVilloraIdentity(this IServiceCollection services)
    {
        services.AddSingleton(sp =>
        {
            var configuration = sp.GetRequiredService<IConfiguration>();
            var environment = sp.GetRequiredService<IHostEnvironment>();
            return new TokenHasher(ReadTokenHashKey(configuration, environment));
        });
        services.AddSingleton(SessionLifetimes.Resident);
        services.AddScoped<ISecurityEventRecorder, DbSecurityEventRecorder>();
        services.AddScoped<SessionService>();
        services.AddSingleton<CsrfProtection>();
        services.AddSingleton(sp => LocalFakeOrNull(
            sp.GetRequiredService<IConfiguration>(), sp.GetRequiredService<IHostEnvironment>(), sp.GetRequiredService<TimeProvider>()));
        return services;
    }

    /// <summary>Fails startup on unsafe configuration instead of on the first sign-in.</summary>
    public static void ValidateIdentityConfiguration(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);
        // The build-time OpenAPI generator starts the app without secrets; it never serves requests.
        if (System.Reflection.Assembly.GetEntryAssembly()?.GetName().Name == "GetDocument.Insider")
        {
            return;
        }

        _ = app.Services.GetRequiredService<TokenHasher>();
        _ = app.Services.GetRequiredService<LocalFakeHolder>();
    }

    private static byte[] ReadTokenHashKey(IConfiguration configuration, IHostEnvironment environment)
    {
        var configured = configuration[TokenHashKeyKey];
        if (string.IsNullOrWhiteSpace(configured))
        {
            if (environment.IsDevelopment())
            {
                return RandomNumberGenerator.GetBytes(32);
            }

            throw new InvalidOperationException($"{TokenHashKeyKey} must be configured outside Development.");
        }

        byte[] key;
        try
        {
            key = Convert.FromBase64String(configured);
        }
        catch (FormatException)
        {
            throw new InvalidOperationException($"{TokenHashKeyKey} must be base64.");
        }

        return key.Length >= 32 ? key : throw new InvalidOperationException($"{TokenHashKeyKey} must be at least 32 bytes.");
    }

    private static LocalFakeHolder LocalFakeOrNull(IConfiguration configuration, IHostEnvironment environment, TimeProvider clock)
    {
        var section = configuration.GetSection(LocalFakeSection);
        if (!section.GetValue<bool>("Enabled"))
        {
            return new LocalFakeHolder(null);
        }

        if (!environment.IsDevelopment())
        {
            throw new InvalidOperationException("The local fake sign-in provider may only run in Development.");
        }

        var personas = new List<LocalPersona>();
        foreach (var p in section.GetSection("Personas").GetChildren())
        {
            var code = p["Code"];
            var subject = p["Subject"];
            if (!IndianMobileNumber.TryNormalize(p["Phone"], out var phone) || string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(subject))
            {
                throw new InvalidOperationException($"{LocalFakeSection}:Personas:{p.Key} needs a valid Phone, a Code and a Subject.");
            }

            personas.Add(new LocalPersona(phone, code, subject));
        }

        return new LocalFakeHolder(new LocalFakeSignIn(personas, clock));
    }
}

/// <summary>The local fake provider, or null when sign-in has no provider configured.</summary>
public sealed record LocalFakeHolder(LocalFakeSignIn? Provider);

/// <summary>Writes security events into the same DbContext so they commit with the change they describe.</summary>
internal sealed class DbSecurityEventRecorder(TimeProvider clock) : ISecurityEventRecorder
{
    public void Record(DbContext db, SecurityEventInput securityEvent)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(securityEvent);
        db.Add(new SecurityEvent
        {
            Id = Guid.CreateVersion7(),
            OccurredAt = clock.GetUtcNow(),
            Action = securityEvent.Action,
            ActorKind = securityEvent.ActorKind,
            ActorId = securityEvent.ActorId,
            TargetType = securityEvent.TargetType,
            TargetId = securityEvent.TargetId,
            Reason = securityEvent.Reason,
            CorrelationId = securityEvent.CorrelationId,
        });
    }
}

/// <summary>
/// Browser CSRF protection for cookie sessions: the exact same-origin <c>Origin</c> header plus a token that is an
/// HMAC of an HttpOnly context cookie. The context rotates on sign-in and sign-out.
/// </summary>
public sealed class CsrfProtection
{
    public const string HeaderName = "X-CSRF-Token";
    public const string ContextCookie = "villora_csrf";

    private readonly byte[] _key = RandomNumberGenerator.GetBytes(32);

    /// <summary>Returns the token for the current context, creating a context cookie if there is none.</summary>
    public string Issue(HttpContext http, bool rotate = false)
    {
        ArgumentNullException.ThrowIfNull(http);
        var context = rotate ? null : http.Request.Cookies[ContextCookie];
        if (string.IsNullOrEmpty(context) || context.Length > 64)
        {
            context = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
            http.Response.Cookies.Append(ContextCookie, context, SessionCookies.Options("/api/v1", expires: null));
        }

        return TokenFor(context);
    }

    public bool IsValid(HttpContext http)
    {
        ArgumentNullException.ThrowIfNull(http);
        var request = http.Request;
        var expectedOrigin = request.Scheme + "://" + request.Host.Value;
        if (!string.Equals(request.Headers.Origin.ToString(), expectedOrigin, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var context = request.Cookies[ContextCookie];
        var presented = request.Headers[HeaderName].ToString();
        if (string.IsNullOrEmpty(context) || string.IsNullOrEmpty(presented))
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(
            System.Text.Encoding.ASCII.GetBytes(TokenFor(context)), System.Text.Encoding.ASCII.GetBytes(presented));
    }

    public static void Clear(HttpContext http) =>
        http.Response.Cookies.Delete(ContextCookie, SessionCookies.Options("/api/v1", expires: null));

    private string TokenFor(string context) =>
        Convert.ToHexString(HMACSHA256.HashData(_key, System.Text.Encoding.UTF8.GetBytes("csrf:" + context)));
}

/// <summary>Cookie names and flags for browser sessions. Host-only (no Domain), Secure, HttpOnly, SameSite=Strict.</summary>
public static class SessionCookies
{
    public const string Access = "villora_access";
    public const string Refresh = "villora_refresh";
    public const string AccessPath = "/api/v1";
    public const string RefreshPath = "/api/v1/auth/web/refresh";

    public static CookieOptions Options(string path, DateTimeOffset? expires) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = path,
        Expires = expires,
        IsEssential = true,
    };
}
