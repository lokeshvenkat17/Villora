using System.Globalization;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http.HttpResults;
using Villora.Api.Hosting;
using Villora.Api.Persistence;
using Villora.Modules.Identity.Application;
using Villora.Modules.Identity.Domain;

namespace Villora.Api.Identity;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record StartChallengeRequest(string? Phone);

public sealed record ChallengeResponse(string ChallengeId, DateTimeOffset ExpiresAt, DateTimeOffset ResendAfter);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record VerifyChallengeRequest(string? Otp);

public sealed record ProofResponse(string ExternalToken);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ExchangeRequest(string? ExternalToken);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record NativeRefreshRequest(string? RefreshToken);

public sealed record NativeSessionResponse(string AccessToken, string TokenType, int ExpiresIn, string RefreshToken);

public sealed record WebSessionResponse(bool Authenticated, string CsrfToken);

public sealed record CsrfResponse(string CsrfToken);

public sealed record MeProfile(string DisplayName);

public sealed record MeResponse(Guid Id, MeProfile Profile, string SessionChannel, DateTimeOffset SignedInAt);

/// <summary>
/// Sign-in and sessions (task 2, ADR 0008). Native clients get keys in JSON and send <c>Authorization: Bearer</c>;
/// browsers get HttpOnly cookies and must send the CSRF token and an exact same-origin <c>Origin</c> on every
/// unsafe request. The two transports use different routes, never a request flag. Every failure is generic.
/// </summary>
public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder v1)
    {
        var auth = v1.MapGroup("/auth").WithTags("Authentication");

        // The local fake's challenge routes answer 404 unless the fake is enabled (Development only).
        {
            auth.MapPost("/otp/challenges", StartChallenge)
                .RequireRateLimiting(RateLimitingSetup.AuthStart)
                .WithName("StartOtpChallenge")
                .WithSummary("Local development only: start a sign-in challenge for a synthetic number")
                .Produces<ChallengeResponse>(StatusCodes.Status202Accepted)
                .ProducesProblem(StatusCodes.Status404NotFound)
                .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
                .ProducesProblem(StatusCodes.Status429TooManyRequests);

            auth.MapPost("/otp/challenges/{challengeId}/verify", VerifyChallenge)
                .RequireRateLimiting(RateLimitingSetup.AuthStart)
                .WithName("VerifyOtpChallenge")
                .WithSummary("Local development only: verify the synthetic code and get a one-use proof")
                .Produces<ProofResponse>()
                .ProducesProblem(StatusCodes.Status401Unauthorized)
                .ProducesProblem(StatusCodes.Status404NotFound)
                .ProducesProblem(StatusCodes.Status429TooManyRequests);
        }

        auth.MapPost("/external/exchange", ExchangeNativeAsync)
            .RequireRateLimiting(RateLimitingSetup.AuthExchange)
            .WithName("ExchangeProofNative")
            .WithSummary("Native apps: exchange a provider proof for a Villora session")
            .Produces<NativeSessionResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        auth.MapPost("/sessions/refresh", RefreshNativeAsync)
            .RequireRateLimiting(RateLimitingSetup.AuthRefresh)
            .WithName("RefreshSessionNative")
            .WithSummary("Native apps: rotate the session keys")
            .Produces<NativeSessionResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        auth.MapGet("/csrf", IssueCsrf)
            .WithName("GetCsrfToken")
            .WithSummary("Browsers: get the CSRF token for unsafe requests")
            .Produces<CsrfResponse>();

        auth.MapPost("/web/exchange", ExchangeWebAsync)
            .RequireRateLimiting(RateLimitingSetup.AuthExchange)
            .WithName("ExchangeProofWeb")
            .WithSummary("Browsers: exchange a provider proof for a cookie session")
            .Produces<WebSessionResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        auth.MapPost("/web/refresh", RefreshWebAsync)
            .RequireRateLimiting(RateLimitingSetup.AuthRefresh)
            .WithName("RefreshSessionWeb")
            .WithSummary("Browsers: rotate the session cookies")
            .Produces<WebSessionResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        auth.MapDelete("/sessions/current", SignOutAsync)
            .WithName("SignOut")
            .WithSummary("End the current session")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        auth.MapDelete("/sessions", SignOutEverywhereAsync)
            .WithName("SignOutEverywhere")
            .WithSummary("End every session of the signed-in user (needs a sign-in within the last 5 minutes)")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        v1.MapGet("/me", GetMeAsync)
            .WithTags("Account")
            .WithName("GetMe")
            .WithSummary("The signed-in account")
            .Produces<MeResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        return v1;
    }

    public static readonly TimeSpan RecentAuthentication = TimeSpan.FromMinutes(5);

    private static IResult StartChallenge(StartChallengeRequest request, LocalFakeHolder fake, HttpContext http)
    {
        if (fake.Provider is null)
        {
            return Problem(StatusCodes.Status404NotFound, "not_found");
        }

        var result = fake.Provider.Start(request.Phone);
        return result.Outcome switch
        {
            ChallengeStartOutcome.InvalidPhone => Results.Problem(
                statusCode: StatusCodes.Status422UnprocessableEntity,
                extensions: new Dictionary<string, object?>
                {
                    ["code"] = "validation_failed",
                    ["errors"] = new Dictionary<string, string[]> { ["phone"] = ["invalid_indian_mobile"] },
                }),
            ChallengeStartOutcome.Throttled => Throttled(http, result.RetryAfter),
            _ => TypedResults.Accepted((string?)null, new ChallengeResponse(result.ChallengeId!, result.ExpiresAt, result.ResendAfter)),
        };
    }

    private static IResult VerifyChallenge(string challengeId, VerifyChallengeRequest request, LocalFakeHolder fake, HttpContext http)
    {
        if (fake.Provider is null)
        {
            return Problem(StatusCodes.Status404NotFound, "not_found");
        }

        if (challengeId.Length > 64)
        {
            return Problem(StatusCodes.Status401Unauthorized, "invalid_proof");
        }

        var result = fake.Provider.Verify(challengeId, request.Otp);
        return result.Outcome switch
        {
            ChallengeVerifyOutcome.Verified => TypedResults.Ok(new ProofResponse(result.Proof!)),
            ChallengeVerifyOutcome.Throttled => Throttled(http, result.RetryAfter),
            _ => Problem(StatusCodes.Status401Unauthorized, "invalid_proof"),
        };
    }

    private static async Task<IResult> ExchangeNativeAsync(
        ExchangeRequest request, HttpContext http, LocalFakeHolder fake, VilloraDbContext db, SessionService sessions,
        SessionLifetimes lifetimes, CancellationToken ct)
    {
        if (SessionAuthentication.HasCookieCredentials(http))
        {
            return Problem(StatusCodes.Status401Unauthorized, "invalid_session");
        }

        var keys = await StartAsync(request, http, fake, db, sessions, SessionChannel.Native, ct);
        return keys is null ? Problem(StatusCodes.Status401Unauthorized, "invalid_proof") : TypedResults.Ok(Native(keys, lifetimes));
    }

    private static async Task<IResult> ExchangeWebAsync(
        ExchangeRequest request, HttpContext http, LocalFakeHolder fake, VilloraDbContext db, SessionService sessions,
        CsrfProtection csrf, CancellationToken ct)
    {
        if (!csrf.IsValid(http))
        {
            return Problem(StatusCodes.Status403Forbidden, "csrf_failed");
        }

        var keys = await StartAsync(request, http, fake, db, sessions, SessionChannel.Web, ct);
        if (keys is null)
        {
            return Problem(StatusCodes.Status401Unauthorized, "invalid_proof");
        }

        SetWebCookies(http, keys);
        return TypedResults.Ok(new WebSessionResponse(true, csrf.Issue(http, rotate: true)));
    }

    private static async Task<IssuedKeys?> StartAsync(
        ExchangeRequest request, HttpContext http, LocalFakeHolder fake, VilloraDbContext db, SessionService sessions,
        string channel, CancellationToken ct)
    {
        var identity = fake.Provider?.ConsumeProof(request.ExternalToken);
        if (identity is null)
        {
            return null;
        }

        var result = await sessions.StartAsync(
            db, identity.Issuer, identity.Subject, identity.AuthenticatedAt, channel, CorrelationId.Get(http), ct);
        return result.Outcome == StartOutcome.Started ? result.Keys : null;
    }

    private static async Task<IResult> RefreshNativeAsync(
        NativeRefreshRequest request, HttpContext http, VilloraDbContext db, SessionService sessions, SessionLifetimes lifetimes,
        CancellationToken ct)
    {
        if (string.IsNullOrEmpty(request.RefreshToken) || request.RefreshToken.Length > 128 || SessionAuthentication.HasCookieCredentials(http))
        {
            return Problem(StatusCodes.Status401Unauthorized, "invalid_session");
        }

        var keys = await sessions.RefreshAsync(db, request.RefreshToken, SessionChannel.Native, CorrelationId.Get(http), ct);
        return keys is null ? Problem(StatusCodes.Status401Unauthorized, "invalid_session") : TypedResults.Ok(Native(keys, lifetimes));
    }

    private static async Task<IResult> RefreshWebAsync(
        HttpContext http, VilloraDbContext db, SessionService sessions, CsrfProtection csrf, CancellationToken ct)
    {
        if (!csrf.IsValid(http))
        {
            return Problem(StatusCodes.Status403Forbidden, "csrf_failed");
        }

        var refresh = http.Request.Cookies[SessionCookies.Refresh];
        var keys = string.IsNullOrEmpty(refresh) || refresh.Length > 128
            ? null
            : await sessions.RefreshAsync(db, refresh, SessionChannel.Web, CorrelationId.Get(http), ct);
        if (keys is null)
        {
            // End the dead session's cookies but keep the CSRF context, so the user can sign in again.
            ClearSessionCookies(http);
            return Problem(StatusCodes.Status401Unauthorized, "invalid_session");
        }

        SetWebCookies(http, keys);
        return TypedResults.Ok(new WebSessionResponse(true, csrf.Issue(http)));
    }

    private static async Task<IResult> SignOutAsync(
        HttpContext http, VilloraDbContext db, SessionService sessions, CsrfProtection csrf, CancellationToken ct)
    {
        var auth = await SessionAuthentication.AuthenticateAsync(http, db, sessions, csrf, ct);
        if (auth.Problem is not null)
        {
            return auth.Problem;
        }

        await sessions.RevokeAsync(db, auth.Actor!.SessionId, "sign_out", CorrelationId.Get(http), ct);
        ClearWebCookies(http);
        return TypedResults.NoContent();
    }

    private static async Task<IResult> SignOutEverywhereAsync(
        HttpContext http, VilloraDbContext db, SessionService sessions, CsrfProtection csrf, TimeProvider clock,
        ISecurityEventRecorder audit, CancellationToken ct)
    {
        var auth = await SessionAuthentication.AuthenticateAsync(http, db, sessions, csrf, ct);
        if (auth.Problem is not null)
        {
            return auth.Problem;
        }

        var actor = auth.Actor!;
        if (actor.AuthenticatedAt + RecentAuthentication < clock.GetUtcNow())
        {
            return Problem(StatusCodes.Status403Forbidden, "recent_authentication_required");
        }

        var count = await sessions.RevokeAllAsync(db, actor.UserId, "sign_out_everywhere", ct);
        audit.Record(db, new SecurityEventInput(
            "session.revoked_all", "user", actor.UserId.ToString(), "user", actor.UserId.ToString(),
            count.ToString(CultureInfo.InvariantCulture) + " sessions", CorrelationId.Get(http)));
        await db.SaveChangesAsync(ct);
        ClearWebCookies(http);
        return TypedResults.NoContent();
    }

    private static Ok<CsrfResponse> IssueCsrf(HttpContext http, CsrfProtection csrf) =>
        TypedResults.Ok(new CsrfResponse(csrf.Issue(http)));

    private static async Task<IResult> GetMeAsync(
        HttpContext http, VilloraDbContext db, SessionService sessions, CsrfProtection csrf, CancellationToken ct)
    {
        var auth = await SessionAuthentication.AuthenticateAsync(http, db, sessions, csrf, ct);
        if (auth.Problem is not null)
        {
            return auth.Problem;
        }

        var actor = auth.Actor!;
        return TypedResults.Ok(new MeResponse(actor.UserId, new MeProfile(actor.DisplayName), actor.Channel, actor.AuthenticatedAt));
    }

    private static NativeSessionResponse Native(IssuedKeys keys, SessionLifetimes lifetimes) =>
        new(keys.AccessKey, "Bearer", (int)lifetimes.Access.TotalSeconds, keys.RefreshKey);

    private static void SetWebCookies(HttpContext http, IssuedKeys keys)
    {
        http.Response.Cookies.Append(SessionCookies.Access, keys.AccessKey, SessionCookies.Options(SessionCookies.AccessPath, keys.AccessExpiresAt));
        http.Response.Cookies.Append(SessionCookies.Refresh, keys.RefreshKey, SessionCookies.Options(SessionCookies.RefreshPath, keys.RefreshExpiresAt));
    }

    private static void ClearWebCookies(HttpContext http)
    {
        ClearSessionCookies(http);
        CsrfProtection.Clear(http);
    }

    private static void ClearSessionCookies(HttpContext http)
    {
        http.Response.Cookies.Delete(SessionCookies.Access, SessionCookies.Options(SessionCookies.AccessPath, null));
        http.Response.Cookies.Delete(SessionCookies.Refresh, SessionCookies.Options(SessionCookies.RefreshPath, null));
    }

    private static IResult Throttled(HttpContext http, TimeSpan retryAfter)
    {
        http.Response.Headers.RetryAfter = Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
        return Problem(StatusCodes.Status429TooManyRequests, "rate_limited");
    }

    internal static IResult Problem(int status, string code) =>
        Results.Problem(statusCode: status, extensions: new Dictionary<string, object?> { ["code"] = code });
}

/// <summary>Resolves the signed-in actor from exactly one credential: a bearer key (native) or cookies (web).</summary>
public static class SessionAuthentication
{
    public sealed record Result(SessionActor? Actor, IResult? Problem);

    public static bool HasCookieCredentials(HttpContext http) =>
        http.Request.Cookies.ContainsKey(SessionCookies.Access) || http.Request.Cookies.ContainsKey(SessionCookies.Refresh);

    public static async Task<Result> AuthenticateAsync(
        HttpContext http, VilloraDbContext db, SessionService sessions, CsrfProtection csrf, CancellationToken ct)
    {
        var authorization = http.Request.Headers.Authorization.ToString();
        var bearer = authorization.StartsWith("Bearer ", StringComparison.Ordinal) ? authorization["Bearer ".Length..].Trim() : null;
        var cookie = http.Request.Cookies[SessionCookies.Access];

        // Mixed credentials are ambiguous, so they are refused rather than guessed between.
        if ((bearer is null) == (cookie is null) || (bearer ?? cookie)!.Length > 128)
        {
            return new Result(null, AuthEndpoints.Problem(StatusCodes.Status401Unauthorized, "invalid_session"));
        }

        if (cookie is not null && !HttpMethods.IsGet(http.Request.Method) && !csrf.IsValid(http))
        {
            return new Result(null, AuthEndpoints.Problem(StatusCodes.Status403Forbidden, "csrf_failed"));
        }

        var actor = await sessions.AuthenticateAsync(db, bearer ?? cookie!, bearer is null ? SessionChannel.Web : SessionChannel.Native, ct);
        return actor is null
            ? new Result(null, AuthEndpoints.Problem(StatusCodes.Status401Unauthorized, "invalid_session"))
            : new Result(actor, null);
    }
}
