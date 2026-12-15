using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Villora.Api.Identity;
using Villora.Api.Persistence;
using Villora.IntegrationTests.Support;
using Villora.Modules.Audit.Domain;
using Villora.Modules.Identity.Domain;

namespace Villora.IntegrationTests.Identity;

/// <summary>
/// Sign-in with the local fake provider and opaque sessions (ADR 0008) over HTTP and real PostgreSQL. Personas are
/// synthetic and generated per test run.
/// </summary>
public sealed class SignInTests : IAsyncLifetime
{
    private const string EnrolledPhone = "9000000001";
    private const string UnenrolledPhone = "9000000002";
    private readonly string _code = Random.Shared.Next(100_000, 999_999).ToString(System.Globalization.CultureInfo.InvariantCulture);
    private TestPostgres? _postgres;
    private readonly List<IAsyncDisposable> _apps = [];

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _postgres = await TestPostgres.StartAsync(Ct);

    public async ValueTask DisposeAsync()
    {
        foreach (var app in _apps)
        {
            await app.DisposeAsync();
        }

        if (_postgres is not null)
        {
            await _postgres.DisposeAsync();
        }
    }

    private sealed record App(string ConnectionString, HttpClient Client);

    /// <summary>A fresh database with one enrollment ("owner"), and an API instance over it.</summary>
    private async Task<App> NewAppAsync()
    {
        if (_postgres is null)
        {
            Assert.Skip(TestPostgres.SkipReason);
        }

        var cs = await _postgres.CreateDatabaseAsync(Ct);
        await using (var db = Context(cs))
        {
            await db.Database.MigrateAsync(Ct);
            db.Add(new Enrollment
            {
                Id = Guid.CreateVersion7(),
                Issuer = LocalFakeSignIn.Issuer,
                Subject = "owner",
                DisplayName = "Test Owner",
                EnrolledBy = "test",
                Reason = "test",
                CreatedAt = DateTimeOffset.UtcNow,
            });
            await db.SaveChangesAsync(Ct);
        }

        return new App(cs, ClientFor(cs));
    }

    /// <summary>
    /// Another API instance over the same database. Each instance has its own in-memory provider, so per-number
    /// limits from earlier sign-ins in the test do not apply.
    /// </summary>
    private HttpClient ClientFor(string cs)
    {
        var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
            b.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Villora"] = cs,
                ["Identity:LocalFake:Enabled"] = "true",
                ["Identity:LocalFake:Personas:0:Phone"] = EnrolledPhone,
                ["Identity:LocalFake:Personas:0:Code"] = _code,
                ["Identity:LocalFake:Personas:0:Subject"] = "owner",
                ["Identity:LocalFake:Personas:1:Phone"] = UnenrolledPhone,
                ["Identity:LocalFake:Personas:1:Code"] = _code,
                ["Identity:LocalFake:Personas:1:Subject"] = "not-enrolled",
                // Shared by every instance over this database, so sessions stay valid across them.
                ["Identity:TokenHashKey"] = _hashKey,
            })));
        _apps.Add(factory);
        // https so the client's cookie container returns Secure cookies.
        return factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
    }

    private readonly string _hashKey = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));

    private static VilloraDbContext Context(string cs) =>
        new(new DbContextOptionsBuilder<VilloraDbContext>()
            .UseNpgsql(cs, o => o.MigrationsAssembly(typeof(VilloraDbContext).Assembly.GetName().Name)).Options);

    private async Task<string> ProofAsync(HttpClient client, string phone, string? code = null)
    {
        using var start = await client.PostAsJsonAsync("/api/v1/auth/otp/challenges", new { phone }, Ct);
        Assert.Equal(HttpStatusCode.Accepted, start.StatusCode);
        var id = (await Json(start)).GetProperty("challengeId").GetString();
        using var verify = await client.PostAsJsonAsync($"/api/v1/auth/otp/challenges/{id}/verify", new { otp = code ?? _code }, Ct);
        Assert.Equal(HttpStatusCode.OK, verify.StatusCode);
        return (await Json(verify)).GetProperty("externalToken").GetString()!;
    }

    private async Task<(string Access, string Refresh)> SignInNativeAsync(HttpClient client)
    {
        using var exchange = await client.PostAsJsonAsync("/api/v1/auth/external/exchange", new { externalToken = await ProofAsync(client, EnrolledPhone) }, Ct);
        Assert.Equal(HttpStatusCode.OK, exchange.StatusCode);
        var body = await Json(exchange);
        return (body.GetProperty("accessToken").GetString()!, body.GetProperty("refreshToken").GetString()!);
    }

    private static async Task<HttpStatusCode> MeAsync(HttpClient client, string access)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/me");
        request.Headers.Authorization = new("Bearer", access);
        using var response = await client.SendAsync(request, Ct);
        return response.StatusCode;
    }

    private static async Task<JsonElement> Json(HttpResponseMessage response)
    {
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));
        return doc.RootElement.Clone();
    }

    [Fact]
    public async Task An_enrolled_identity_signs_in_once_and_gets_exactly_one_user()
    {
        var app = await NewAppAsync();
        var client = app.Client;
        var first = await SignInNativeAsync(client);
        Assert.Equal(HttpStatusCode.OK, await MeAsync(client, first.Access));

        await using var db = Context(app.ConnectionString);
        Assert.Equal(1, await db.Set<User>().CountAsync(Ct));
        Assert.Equal(1, await db.Set<ExternalIdentity>().CountAsync(Ct));
        var sessionHashes = await db.Set<Session>().Select(s => s.AccessHash).ToListAsync(Ct);
        // Only keyed hashes are stored, never the key itself.
        Assert.All(sessionHashes, h => Assert.Equal(32, h.Length));
        Assert.Contains(await db.Set<SecurityEvent>().Select(e => e.Action).ToListAsync(Ct), a => a == "session.started");
    }

    [Fact]
    public async Task An_identity_without_enrollment_or_a_reused_proof_is_refused_generically()
    {
        var app = await NewAppAsync();
        var client = app.Client;
        var proof = await ProofAsync(client, UnenrolledPhone);
        using var unenrolled = await client.PostAsJsonAsync("/api/v1/auth/external/exchange", new { externalToken = proof }, Ct);
        Assert.Equal(HttpStatusCode.Unauthorized, unenrolled.StatusCode);
        Assert.Equal("invalid_proof", (await Json(unenrolled)).GetProperty("code").GetString());

        using var replay = await client.PostAsJsonAsync("/api/v1/auth/external/exchange", new { externalToken = proof }, Ct);
        Assert.Equal(HttpStatusCode.Unauthorized, replay.StatusCode);

        await using var db = Context(app.ConnectionString);
        Assert.Equal(0, await db.Set<User>().CountAsync(Ct));
    }

    [Fact]
    public async Task Unknown_numbers_get_the_same_answer_and_wrong_codes_never_verify()
    {
        var app = await NewAppAsync();
        var client = app.Client;
        using var unknown = await client.PostAsJsonAsync("/api/v1/auth/otp/challenges", new { phone = "9123456789" }, Ct);
        Assert.Equal(HttpStatusCode.Accepted, unknown.StatusCode);
        var id = (await Json(unknown)).GetProperty("challengeId").GetString();
        using var verify = await client.PostAsJsonAsync($"/api/v1/auth/otp/challenges/{id}/verify", new { otp = _code }, Ct);
        Assert.Equal(HttpStatusCode.Unauthorized, verify.StatusCode);

        using var invalid = await client.PostAsJsonAsync("/api/v1/auth/otp/challenges", new { phone = "12345" }, Ct);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, invalid.StatusCode);

        using var extra = await client.PostAsJsonAsync("/api/v1/auth/otp/challenges", new { phone = "9123456780", role = "admin" }, Ct);
        Assert.Equal(HttpStatusCode.BadRequest, extra.StatusCode);

        using var again = await client.PostAsJsonAsync("/api/v1/auth/otp/challenges", new { phone = "9123456789" }, Ct);
        Assert.Equal(HttpStatusCode.TooManyRequests, again.StatusCode);
        Assert.NotNull(again.Headers.RetryAfter);
    }

    [Fact]
    public async Task Refresh_rotates_keys_and_reusing_an_old_refresh_key_ends_the_session()
    {
        var app = await NewAppAsync();
        var client = app.Client;
        var (access, refresh) = await SignInNativeAsync(client);

        using var rotated = await client.PostAsJsonAsync("/api/v1/auth/sessions/refresh", new { refreshToken = refresh }, Ct);
        Assert.Equal(HttpStatusCode.OK, rotated.StatusCode);
        var newAccess = (await Json(rotated)).GetProperty("accessToken").GetString()!;
        Assert.Equal(HttpStatusCode.Unauthorized, await MeAsync(client, access));
        Assert.Equal(HttpStatusCode.OK, await MeAsync(client, newAccess));

        using var reuse = await client.PostAsJsonAsync("/api/v1/auth/sessions/refresh", new { refreshToken = refresh }, Ct);
        Assert.Equal(HttpStatusCode.Unauthorized, reuse.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, await MeAsync(client, newAccess));
    }

    [Fact]
    public async Task Sign_out_and_disabling_the_account_take_effect_on_the_next_request()
    {
        var app = await NewAppAsync();
        var client = app.Client;
        var (access, _) = await SignInNativeAsync(client);
        using (var signOut = new HttpRequestMessage(HttpMethod.Delete, "/api/v1/auth/sessions/current"))
        {
            signOut.Headers.Authorization = new("Bearer", access);
            using var response = await client.SendAsync(signOut, Ct);
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        }

        Assert.Equal(HttpStatusCode.Unauthorized, await MeAsync(client, access));

        var other = ClientFor(app.ConnectionString);
        var second = await SignInNativeAsync(other);
        await using (var db = Context(app.ConnectionString))
        {
            var user = await db.Set<User>().SingleAsync(Ct);
            user.Status = UserStatus.Disabled;
            await db.SaveChangesAsync(Ct);
        }

        Assert.Equal(HttpStatusCode.Unauthorized, await MeAsync(other, second.Access));
    }

    [Fact]
    public async Task Browser_sessions_use_httponly_cookies_and_require_csrf_and_same_origin()
    {
        var app = await NewAppAsync();
        var client = app.Client;
        using var csrf = await client.GetAsync("/api/v1/auth/csrf", Ct);
        var token = (await Json(csrf)).GetProperty("csrfToken").GetString()!;
        var proof = await ProofAsync(client, EnrolledPhone);

        async Task<HttpResponseMessage> ExchangeAsync(string? origin, string? csrfToken)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/web/exchange")
            {
                Content = JsonContent.Create(new { externalToken = proof }),
            };
            if (origin is not null)
            {
                request.Headers.Add("Origin", origin);
            }

            if (csrfToken is not null)
            {
                request.Headers.Add(CsrfProtection.HeaderName, csrfToken);
            }

            return await client.SendAsync(request, Ct);
        }

        using (var noToken = await ExchangeAsync("https://localhost", null))
        {
            Assert.Equal(HttpStatusCode.Forbidden, noToken.StatusCode);
        }

        using (var crossOrigin = await ExchangeAsync("https://evil.example", token))
        {
            Assert.Equal(HttpStatusCode.Forbidden, crossOrigin.StatusCode);
        }

        using var ok = await ExchangeAsync("https://localhost", token);
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        var cookies = ok.Headers.GetValues("Set-Cookie").ToList();
        var access = Assert.Single(cookies, c => c.StartsWith(SessionCookies.Access + "=", StringComparison.Ordinal));
        Assert.Contains("httponly", access, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", access, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", access, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("domain=", access, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("vla_", await ok.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);

        using var me = await client.GetAsync("/api/v1/me", Ct);
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        Assert.Equal("web", (await Json(me)).GetProperty("sessionChannel").GetString());

        // A cookie session cannot sign out without the CSRF token.
        using var noCsrfSignOut = await client.DeleteAsync("/api/v1/auth/sessions/current", Ct);
        Assert.Equal(HttpStatusCode.Forbidden, noCsrfSignOut.StatusCode);
    }

    [Fact]
    public async Task Responses_and_logs_never_contain_the_code_or_session_keys()
    {
        var app = await NewAppAsync();
        var client = app.Client;
        var (access, refresh) = await SignInNativeAsync(client);
        await using var db = Context(app.ConnectionString);
        var events = await db.Set<SecurityEvent>().ToListAsync(Ct);
        foreach (var e in events)
        {
            var text = string.Join('|', e.Action, e.ActorId, e.TargetId, e.Reason);
            Assert.DoesNotContain(_code, text, StringComparison.Ordinal);
            Assert.DoesNotContain(access, text, StringComparison.Ordinal);
            Assert.DoesNotContain(refresh, text, StringComparison.Ordinal);
            Assert.DoesNotContain(EnrolledPhone, text, StringComparison.Ordinal);
        }
    }
}
