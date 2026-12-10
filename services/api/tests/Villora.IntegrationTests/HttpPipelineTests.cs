using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Villora.Api.Hosting;

namespace Villora.IntegrationTests;

/// <summary>
/// Exercises the shared HTTP pipeline (correlation, headers, Problem Details) against endpoints that
/// misbehave on purpose. The production Program cannot host such endpoints.
/// </summary>
public class HttpPipelineTests : IAsyncLifetime
{
    private WebApplication _app = null!;
    private HttpClient _client = null!;

    public async ValueTask InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddVilloraProblemDetails(builder.Configuration);
        _app = builder.Build();
        _app.UseVilloraHttpPipeline();
        _app.MapGet("/boom", () =>
        {
            throw new InvalidOperationException("secret detail Bearer abc.def must never reach a client");
        });
        _app.MapGet("/ok", () => "ok");
        await _app.StartAsync();
        _client = _app.GetTestClient();
    }

    public async ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        _client.Dispose();
        await _app.DisposeAsync();
    }

    [Fact]
    public async Task Generates_correlation_id_when_absent()
    {
        var response = await _client.GetAsync("/ok", TestContext.Current.CancellationToken);

        var id = Assert.Single(response.Headers.GetValues(CorrelationId.HeaderName));
        Assert.True(CorrelationId.IsValid(id));
    }

    [Fact]
    public async Task Echoes_valid_correlation_id()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/ok");
        request.Headers.Add(CorrelationId.HeaderName, "client-id-123");

        var response = await _client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal("client-id-123", Assert.Single(response.Headers.GetValues(CorrelationId.HeaderName)));
    }

    [Fact]
    public async Task Replaces_unsafe_correlation_id()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/ok");
        request.Headers.TryAddWithoutValidation(CorrelationId.HeaderName, "<script>alert(1)</script>");

        var response = await _client.SendAsync(request, TestContext.Current.CancellationToken);

        var id = Assert.Single(response.Headers.GetValues(CorrelationId.HeaderName));
        Assert.True(CorrelationId.IsValid(id));
        Assert.DoesNotContain("<", id);
    }

    [Fact]
    public async Task Unknown_route_returns_problem_json_with_code_and_matching_trace_id()
    {
        var response = await _client.GetAsync("/nope", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal("not_found", body.RootElement.GetProperty("code").GetString());
        Assert.Equal(404, body.RootElement.GetProperty("status").GetInt32());
        Assert.Equal(
            Assert.Single(response.Headers.GetValues(CorrelationId.HeaderName)),
            body.RootElement.GetProperty("traceId").GetString());
    }

    [Fact]
    public async Task Unhandled_exception_returns_generic_500_without_leaking_detail()
    {
        var response = await _client.GetAsync("/boom", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var text = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.DoesNotContain("secret detail", text);
        Assert.DoesNotContain("abc.def", text);
        Assert.DoesNotContain("InvalidOperationException", text);
        Assert.DoesNotContain("   at ", text);
        using var body = JsonDocument.Parse(text);
        Assert.Equal("internal_error", body.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Responses_carry_conservative_headers()
    {
        var response = await _client.GetAsync("/ok", TestContext.Current.CancellationToken);

        Assert.Equal("nosniff", Assert.Single(response.Headers.GetValues("X-Content-Type-Options")));
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
    }
}
