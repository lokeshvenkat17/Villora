using Villora.Api.Commerce;
using Villora.Api.Geography;
using Villora.Api.Health;
using Villora.Api.Hosting;
using Villora.Api.Identity;
using Villora.Api.Logging;
using Villora.Api.Persistence;

// Controlled release step. Handled before building the web host so it never starts a server.
if (args.Length > 0 && args[0] == MigrationCommand.Name)
{
    return await MigrationCommand.RunAsync(args[1..]);
}

if (args.Length > 0 && args[0] == GeographyImportCommand.Name)
{
    return await GeographyImportCommand.RunAsync(args[1..]);
}

if (args.Length > 0 && args[0] == IdentityCommand.Name)
{
    return await IdentityCommand.RunAsync(args[1..]);
}

if (args.Length > 0 && args[0] == CommerceCommand.Name)
{
    return await CommerceCommand.RunAsync(args[1..]);
}

var builder = WebApplication.CreateBuilder(args);

builder.Logging.AddVilloraLogging();
builder.WebHost.ConfigureKestrel(kestrel =>
{
    kestrel.AddServerHeader = false;
    // Image uploads go directly to object storage, so API request bodies stay small.
    kestrel.Limits.MaxRequestBodySize = 1024 * 1024;
});

builder.Services.AddVilloraProblemDetails(builder.Configuration);
builder.Services.AddVilloraCors();
builder.Services.AddVilloraPersistence(builder.Configuration);
builder.Services.AddVilloraRateLimiting();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<PageCursors>();
builder.Services.AddGeographyPublication();
builder.Services.AddVilloraIdentity();
builder.Services.AddScoped<Villora.Modules.Commerce.Application.CommerceService>();
// Malformed or unknown-field JSON is a 400 problem in every environment, never a developer exception page.
builder.Services.Configure<Microsoft.AspNetCore.Routing.RouteHandlerOptions>(o => o.ThrowOnBadRequest = false);
builder.Services.AddOpenApi("v1", options =>
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Info.Title = "Villora API";
        document.Info.Version = "1.0.0";
        DescribeProblemExtensions(document);
        return Task.CompletedTask;
    }));

var app = builder.Build();

// Fail at startup, not on the first request, if the publication scope is misconfigured.
_ = app.Services.GetRequiredService<Villora.Modules.Geography.Reading.PublicationScope>();
app.ValidateIdentityConfiguration();

app.UseVilloraHttpPipeline();
app.UseVilloraCors();
app.UseRateLimiter();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

var v1 = app.MapGroup("/api/v1");
v1.MapHealthEndpoints();
v1.MapGeographyEndpoints();
v1.MapAuthEndpoints();
v1.MapCommerceEndpoints();
app.MapLocalWebApp();

await app.RunAsync();
return 0;

// RFC 9457 extension members that every Villora problem response carries.
static void DescribeProblemExtensions(Microsoft.OpenApi.OpenApiDocument document)
{
    if (document.Components?.Schemas is { } schemas
        && schemas.TryGetValue("ProblemDetails", out var schema)
        && schema is Microsoft.OpenApi.OpenApiSchema problem)
    {
        problem.Properties ??= new Dictionary<string, Microsoft.OpenApi.IOpenApiSchema>();
        problem.Properties["code"] = new Microsoft.OpenApi.OpenApiSchema
        {
            Type = Microsoft.OpenApi.JsonSchemaType.String,
            Description = "Stable machine-readable Villora error code.",
        };
        problem.Properties["traceId"] = new Microsoft.OpenApi.OpenApiSchema
        {
            Type = Microsoft.OpenApi.JsonSchemaType.String,
            Description = "Correlation ID for this request; quote it in support requests.",
        };
    }
}

// Exposed for WebApplicationFactory-based tests.
public partial class Program;
