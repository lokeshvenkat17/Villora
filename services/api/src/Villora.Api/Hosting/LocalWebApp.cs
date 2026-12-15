using Microsoft.Extensions.FileProviders;

namespace Villora.Api.Hosting;

/// <summary>
/// Development only: serves an exported web build of the resident app from the API's own address, so browser
/// sign-in cookies stay same-origin (they are never sent cross-origin). Configure
/// <c>Hosting:LocalWebAppPath</c> (for example <c>../../../../apps/mobile/dist</c>, relative to the API project).
/// API routes keep their own 404 problems; any other unknown path loads the app.
/// </summary>
public static class LocalWebApp
{
    public const string PathKey = "Hosting:LocalWebAppPath";

    public static void MapLocalWebApp(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var configured = app.Configuration[PathKey];
        if (!app.Environment.IsDevelopment() || string.IsNullOrWhiteSpace(configured))
        {
            return;
        }

        var root = Path.GetFullPath(configured, app.Environment.ContentRootPath);
        var index = Path.Combine(root, "index.html");
        if (!File.Exists(index))
        {
            return;
        }

        var files = new PhysicalFileProvider(root);
        app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = files });
        app.UseStaticFiles(new StaticFileOptions { FileProvider = files });
        app.MapFallback(async context =>
        {
            if (context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase)
                || !HttpMethods.IsGet(context.Request.Method))
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }

            context.Response.ContentType = "text/html; charset=utf-8";
            await context.Response.SendFileAsync(index);
        });
    }
}
