using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Villora.IntegrationTests;

public class CorsTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private const string Allowed = "http://localhost:8081";

    private HttpClient Client(params string[] origins) =>
        factory.WithWebHostBuilder(builder =>
            {
                // Production environment so the Development allowlist in appsettings does not leak into the test.
                builder.UseEnvironment("Production");
                builder.ConfigureAppConfiguration((_, config) =>
                    config.AddInMemoryCollection(origins
                        .Select((origin, index) => KeyValuePair.Create($"Cors:AllowedOrigins:{index}", (string?)origin))
                        // Production refuses to start without a session hashing key; this one is generated per run.
                        .Append(KeyValuePair.Create("Identity:TokenHashKey", (string?)Convert.ToBase64String(
                            System.Security.Cryptography.RandomNumberGenerator.GetBytes(32))))));
            })
            .CreateClient();

    private static HttpRequestMessage Get(string origin) =>
        new(HttpMethod.Get, "/api/v1/health/live") { Headers = { { "Origin", origin } } };

    private static HttpRequestMessage Preflight(string origin, string method = "GET") =>
        new(HttpMethod.Options, "/api/v1/health/live")
        {
            Headers = { { "Origin", origin }, { "Access-Control-Request-Method", method } },
        };

    [Fact]
    public async Task Allowed_origin_gets_cors_headers_and_can_read_the_correlation_id()
    {
        using var client = Client(Allowed);

        var response = await client.SendAsync(Get(Allowed), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(Allowed, Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
        Assert.Contains("X-Correlation-Id", Assert.Single(response.Headers.GetValues("Access-Control-Expose-Headers")));
    }

    [Fact]
    public async Task Preflight_from_allowed_origin_succeeds_for_get()
    {
        using var client = Client(Allowed);

        var response = await client.SendAsync(Preflight(Allowed), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(Allowed, Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
    }

    [Fact]
    public async Task Preflight_for_a_write_method_is_not_granted_yet()
    {
        using var client = Client(Allowed);

        var response = await client.SendAsync(Preflight(Allowed, "DELETE"), TestContext.Current.CancellationToken);

        // The server advertises only GET, which tells the browser the DELETE is refused.
        var advertised = string.Join(',', response.Headers.GetValues("Access-Control-Allow-Methods"));
        Assert.Equal("GET", advertised);
        Assert.DoesNotContain("DELETE", advertised, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Unlisted_origin_gets_no_cors_headers()
    {
        using var client = Client(Allowed);

        var response = await client.SendAsync(Get("https://evil.example.invalid"), TestContext.Current.CancellationToken);

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task No_configured_origins_means_no_cors_at_all()
    {
        using var client = Client();

        var response = await client.SendAsync(Get(Allowed), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Theory]
    [InlineData("*")]
    [InlineData("https://*.example.invalid")]
    [InlineData("http://localhost:8081/")]
    [InlineData("http://localhost:8081/path")]
    [InlineData("ftp://localhost")]
    [InlineData("not a url")]
    public void Wildcards_paths_and_odd_schemes_are_refused_at_startup(string origin)
    {
        Assert.Throws<InvalidOperationException>(() =>
        {
            using var client = Client(origin);
        });
    }
}
