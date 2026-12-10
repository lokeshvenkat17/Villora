using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Villora.IntegrationTests;

public class HealthEndpointTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private HttpClient CreateClient(string? connectionString = "") =>
        factory.WithWebHostBuilder(builder =>
                builder.ConfigureAppConfiguration((_, config) =>
                    config.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:Villora"] = connectionString,
                    })))
            .CreateClient();

    [Fact]
    public async Task Live_returns_ok_without_any_dependency()
    {
        using var client = CreateClient();

        var response = await client.GetAsync("/api/v1/health/live", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal("live", body.RootElement.GetProperty("status").GetString());
        Assert.True(response.Headers.Contains("X-Correlation-Id"));
    }

    [Fact]
    public async Task Ready_is_503_problem_when_connection_string_is_missing()
    {
        using var client = CreateClient("");

        var response = await client.GetAsync("/api/v1/health/ready", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal("not_ready", body.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Ready_is_503_without_leaking_details_when_database_is_unreachable()
    {
        // Port 1 on localhost refuses connections immediately; the password must never be echoed.
        using var client = CreateClient("Host=127.0.0.1;Port=1;Database=x;Username=u;Password=do-not-leak;Timeout=2");

        var response = await client.GetAsync("/api/v1/health/ready", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var text = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.DoesNotContain("do-not-leak", text);
        Assert.DoesNotContain("127.0.0.1", text);
    }

    [Fact]
    public async Task Unknown_api_route_is_problem_json()
    {
        using var client = CreateClient();

        var response = await client.GetAsync("/api/v1/does-not-exist", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Development_openapi_document_describes_health_endpoints_and_problem_extensions()
    {
        using var client = CreateClient();

        var text = await client.GetStringAsync("/openapi/v1.json", TestContext.Current.CancellationToken);

        using var doc = JsonDocument.Parse(text);
        var paths = doc.RootElement.GetProperty("paths");
        Assert.True(paths.TryGetProperty("/api/v1/health/live", out _));
        Assert.True(paths.TryGetProperty("/api/v1/health/ready", out _));
        var problem = doc.RootElement.GetProperty("components").GetProperty("schemas").GetProperty("ProblemDetails");
        Assert.True(problem.GetProperty("properties").TryGetProperty("code", out _));
    }
}
