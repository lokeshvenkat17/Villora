using Microsoft.EntityFrameworkCore;
using Villora.Api.Persistence;

namespace Villora.Api.Health;

public sealed record HealthStatusResponse(string Status);

public static class HealthEndpoints
{
    private static readonly TimeSpan DatabaseCheckTimeout = TimeSpan.FromSeconds(3);

    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder v1)
    {
        var group = v1.MapGroup("/health").WithTags("Health");

        // Process health only. Never touches dependencies.
        group.MapGet("/live", () => TypedResults.Ok(new HealthStatusResponse("live")))
            .WithName("GetLiveness")
            .WithSummary("Process liveness")
            .Produces<HealthStatusResponse>();

        // Required configuration and database. Optional external providers must not be checked here.
        group.MapGet("/ready", GetReadinessAsync)
            .WithName("GetReadiness")
            .WithSummary("Readiness: required configuration and database connectivity")
            .Produces<HealthStatusResponse>()
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        return v1;
    }

    private static async Task<IResult> GetReadinessAsync(
        IConfiguration configuration,
        IServiceProvider services,
        CancellationToken cancellationToken)
    {
        if (!PersistenceSetup.HasConnectionString(configuration))
        {
            return NotReady();
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(DatabaseCheckTimeout);

        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<VilloraDbContext>();
        var canConnect = await db.Database.CanConnectAsync(timeout.Token);
        return canConnect ? TypedResults.Ok(new HealthStatusResponse("ready")) : NotReady();
    }

    // The response deliberately does not say which dependency failed.
    private static IResult NotReady() =>
        Results.Problem(
            statusCode: StatusCodes.Status503ServiceUnavailable,
            extensions: new Dictionary<string, object?> { ["code"] = "not_ready" });
}
