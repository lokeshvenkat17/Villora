namespace Villora.Api.Hosting;

public static class ProblemDetailsSetup
{
    public const string TypeBaseUriKey = "Problems:TypeBaseUri";
    private const string DefaultTypeBaseUri = "https://docs.example.invalid/problems/";

    /// <summary>RFC 9457 responses with a stable <c>code</c> and the correlation ID as <c>traceId</c>.</summary>
    public static IServiceCollection AddVilloraProblemDetails(this IServiceCollection services, IConfiguration configuration)
    {
        var typeBase = configuration[TypeBaseUriKey] ?? DefaultTypeBaseUri;
        services.AddProblemDetails(options =>
            options.CustomizeProblemDetails = context =>
            {
                var problem = context.ProblemDetails;
                var status = problem.Status ?? context.HttpContext.Response.StatusCode;
                problem.Status = status;

                if (!problem.Extensions.TryGetValue("code", out var existing) || existing is null)
                {
                    problem.Extensions["code"] = CodeFor(status);
                }

                problem.Type = typeBase + problem.Extensions["code"];
                problem.Title = TitleFor(status);
                problem.Detail = null;
                problem.Extensions.Remove("exception");
                problem.Extensions["traceId"] = CorrelationId.Get(context.HttpContext);
            });
        return services;
    }

    public static string CodeFor(int status) => status switch
    {
        400 => "bad_request",
        401 => "unauthenticated",
        403 => "forbidden",
        404 => "not_found",
        405 => "method_not_allowed",
        409 => "conflict",
        413 => "payload_too_large",
        415 => "unsupported_media_type",
        422 => "validation_failed",
        429 => "rate_limited",
        500 => "internal_error",
        503 => "service_unavailable",
        _ => $"http_{status}",
    };

    public static string TitleFor(int status) => status switch
    {
        400 => "The request could not be understood",
        401 => "Authentication is required",
        403 => "The action is not permitted",
        404 => "The resource was not found",
        405 => "The method is not allowed",
        409 => "The request conflicts with the current state",
        413 => "The request is too large",
        415 => "The content type is not supported",
        422 => "The request could not be accepted",
        429 => "Too many requests",
        500 => "An unexpected error occurred",
        503 => "The service is temporarily unavailable",
        _ => "The request could not be completed",
    };
}
