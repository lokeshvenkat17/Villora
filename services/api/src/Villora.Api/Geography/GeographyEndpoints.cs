using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Net.Http.Headers;
using Villora.Api.Hosting;
using Villora.Api.Persistence;
using Villora.Modules.Geography.Reading;

namespace Villora.Api.Geography;

/// <summary>
/// Public, read-only browse and search over the imported geography reference (task 1c), limited to the configured
/// <see cref="GeographyPublication">publication scope</see>. These reads never activate a village or create a
/// relationship, and nothing here is an authorization lookup.
/// </summary>
public static class GeographyEndpoints
{
    public const int DefaultLimit = 20;
    public const int MaxLimit = 50;

    // Reference data changes only when an operator promotes a new import, so short public caching is safe.
    private const string PublicCacheControl = "public, max-age=300";

    public static IEndpointRouteBuilder MapGeographyEndpoints(this IEndpointRouteBuilder v1)
    {
        var geography = v1.MapGroup("/geography").WithTags("Geography")
            .RequireRateLimiting(RateLimitingSetup.GeographyBrowse);

        geography.MapGet("/states", ListStatesAsync)
            .WithName("ListStates")
            .WithSummary("States and union territories in the imported reference")
            .Produces<PagedResult<StateSummary>>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        geography.MapGet("/states/{stateId:guid}/districts", ListDistrictsAsync)
            .WithName("ListDistricts")
            .WithSummary("Districts of one state")
            .Produces<PagedResult<DistrictSummary>>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        geography.MapGet("/districts/{districtId:guid}/subdistricts", ListSubdistrictsAsync)
            .WithName("ListSubdistricts")
            .WithSummary("Sub-districts (mandals in Andhra Pradesh) of one district")
            .Produces<PagedResult<SubdistrictSummary>>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        geography.MapGet("/subdistricts/{subdistrictId:guid}/villages", ListVillagesAsync)
            .WithName("ListVillages")
            .WithSummary("Revenue villages of one sub-district")
            .Produces<PagedResult<VillageSummary>>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        var villages = v1.MapGroup("/villages").WithTags("Geography");

        villages.MapGet("/search", SearchVillagesAsync)
            .RequireRateLimiting(RateLimitingSetup.GeographySearch)
            .WithName("SearchVillages")
            .WithSummary("Find revenue villages by English or local name, or by exact LGD code")
            .WithDescription(
                "q is trimmed and Unicode-normalized, then must be 2–80 characters. Optional parent filters must " +
                "agree with each other. Results include district and sub-district names to tell repeated names apart.")
            .Produces<PagedResult<VillageSummary>>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        villages.MapGet("/{villageId:guid}", GetVillageAsync)
            .RequireRateLimiting(RateLimitingSetup.GeographyBrowse)
            .WithName("GetVillage")
            .WithSummary("One revenue village with its hierarchy, gram panchayat coverage and reference source")
            .Produces<VillageDetail>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        villages.MapGet("/{villageId:guid}/gram-panchayats", ListGramPanchayatsAsync)
            .RequireRateLimiting(RateLimitingSetup.GeographyBrowse)
            .WithName("ListVillageGramPanchayats")
            .WithSummary("Gram panchayats with current LGD coverage of the village: zero, one or several")
            .Produces<PagedResult<GramPanchayatCoverage>>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        return v1;
    }

    private static async Task<IResult> ListStatesAsync(
        string? cursor, int? limit, HttpContext http, VilloraDbContext db, PublicationScope scope, PageCursors cursors, CancellationToken ct)
    {
        var query = await BeginAsync(http, db, cursors, cursor, limit, "states", ct);
        if (query.Problem is not null)
        {
            return query.Problem;
        }

        var slice = await GeographyReader.ListStatesAsync(db, scope, query.Language, query.After, query.Limit, ct);
        return PageResult(http, cursors, query, slice);
    }

    private static async Task<IResult> ListDistrictsAsync(
        Guid stateId, string? cursor, int? limit, HttpContext http, VilloraDbContext db, PublicationScope scope, PageCursors cursors, CancellationToken ct)
    {
        var query = await BeginAsync(http, db, cursors, cursor, limit, "districts:" + stateId.ToString("N"), ct);
        if (query.Problem is not null)
        {
            return query.Problem;
        }

        var slice = await GeographyReader.ListDistrictsAsync(db, scope, stateId, query.Language, query.After, query.Limit, ct);
        return slice is null ? NotFound() : PageResult(http, cursors, query, slice);
    }

    private static async Task<IResult> ListSubdistrictsAsync(
        Guid districtId, string? cursor, int? limit, HttpContext http, VilloraDbContext db, PublicationScope scope, PageCursors cursors, CancellationToken ct)
    {
        var query = await BeginAsync(http, db, cursors, cursor, limit, "subdistricts:" + districtId.ToString("N"), ct);
        if (query.Problem is not null)
        {
            return query.Problem;
        }

        var slice = await GeographyReader.ListSubdistrictsAsync(db, scope, districtId, query.Language, query.After, query.Limit, ct);
        return slice is null ? NotFound() : PageResult(http, cursors, query, slice);
    }

    private static async Task<IResult> ListVillagesAsync(
        Guid subdistrictId, string? cursor, int? limit, HttpContext http, VilloraDbContext db, PublicationScope scope, PageCursors cursors, CancellationToken ct)
    {
        var query = await BeginAsync(http, db, cursors, cursor, limit, "villages:" + subdistrictId.ToString("N"), ct);
        if (query.Problem is not null)
        {
            return query.Problem;
        }

        var slice = await GeographyReader.ListVillagesAsync(db, scope, subdistrictId, query.Language, query.After, query.Limit, ct);
        return slice is null ? NotFound() : PageResult(http, cursors, query, slice);
    }

    private static async Task<IResult> SearchVillagesAsync(
        string? q, Guid? stateId, Guid? districtId, Guid? subdistrictId, string? cursor, int? limit,
        HttpContext http, VilloraDbContext db, PublicationScope scope, PageCursors cursors, CancellationToken ct)
    {
        var text = SearchText.Normalize(q);
        var length = SearchText.Length(text);
        if (length < SearchText.MinLength || length > SearchText.MaxLength)
        {
            return InvalidQuery("q", length == 0 ? "required" : length < SearchText.MinLength ? "too_short" : "too_long");
        }

        var filters = string.Join('|', "search", text, stateId?.ToString("N"), districtId?.ToString("N"), subdistrictId?.ToString("N"));
        var query = await BeginAsync(http, db, cursors, cursor, limit, filters, ct);
        if (query.Problem is not null)
        {
            return query.Problem;
        }

        var result = await GeographyReader.SearchVillagesAsync(
            db, scope, new VillageSearch(text, stateId, districtId, subdistrictId), query.Language, query.After, query.Limit, ct);
        return result.Slice is null
            ? InvalidQuery(result.InvalidFilter ?? "filters", "not_found_or_incompatible")
            : PageResult(http, cursors, query, result.Slice);
    }

    private static async Task<IResult> GetVillageAsync(
        Guid villageId, HttpContext http, VilloraDbContext db, PublicationScope scope, CancellationToken ct)
    {
        var language = RequestLanguage.Resolve(http.Request);
        var village = await GeographyReader.GetVillageAsync(db, scope, villageId, language, ct);
        if (village is null)
        {
            return NotFound();
        }

        SetPublicCaching(http, language);
        return TypedResults.Ok(village);
    }

    private static async Task<IResult> ListGramPanchayatsAsync(
        Guid villageId, string? cursor, int? limit, HttpContext http, VilloraDbContext db, PublicationScope scope, PageCursors cursors, CancellationToken ct)
    {
        var query = await BeginAsync(http, db, cursors, cursor, limit, "gram-panchayats:" + villageId.ToString("N"), ct);
        if (query.Problem is not null)
        {
            return query.Problem;
        }

        var slice = await GeographyReader.ListGramPanchayatsAsync(db, scope, villageId, query.Language, query.After, query.Limit, ct);
        return slice is null ? NotFound() : PageResult(http, cursors, query, slice);
    }

    private sealed record PageQuery(string Language, int Limit, Keyset? After, string Binding, IResult? Problem);

    /// <summary>Validates the shared paging inputs and decodes the cursor against the current reference version.</summary>
    private static async Task<PageQuery> BeginAsync(
        HttpContext http, VilloraDbContext db, PageCursors cursors, string? cursor, int? limit, string filters, CancellationToken ct)
    {
        var language = RequestLanguage.Resolve(http.Request);
        var size = limit ?? DefaultLimit;
        if (size is < 1 or > MaxLimit)
        {
            return new PageQuery(language, size, null, string.Empty, InvalidQuery("limit", "out_of_range"));
        }

        var version = await GeographyReader.ReferenceVersionAsync(db, ct);
        var binding = string.Join('\n', filters, language, version);
        if (cursor is null)
        {
            return new PageQuery(language, size, null, binding, null);
        }

        var after = cursors.TryRead(cursor, binding);
        return after is null
            ? new PageQuery(language, size, null, binding, Problem(StatusCodes.Status400BadRequest, "invalid_cursor"))
            : new PageQuery(language, size, after, binding, null);
    }

    private static Ok<PagedResult<T>> PageResult<T>(HttpContext http, PageCursors cursors, PageQuery query, Slice<T> slice)
    {
        var next = slice.Last is null ? null : cursors.Create(query.Binding, slice.Last);
        SetPublicCaching(http, query.Language);
        return TypedResults.Ok(new PagedResult<T>(slice.Items, new PageInfo(slice.HasMore, next)));
    }

    // Only successful responses are cacheable; problems keep the pipeline's default no-store.
    private static void SetPublicCaching(HttpContext http, string language)
    {
        http.Response.Headers.CacheControl = PublicCacheControl;
        http.Response.Headers.Append(HeaderNames.Vary, HeaderNames.AcceptLanguage);
        http.Response.Headers.ContentLanguage = language;
    }

    private static IResult NotFound() => Problem(StatusCodes.Status404NotFound, "not_found");

    private static IResult InvalidQuery(string field, string error) =>
        Results.Problem(
            statusCode: StatusCodes.Status400BadRequest,
            extensions: new Dictionary<string, object?>
            {
                ["code"] = "invalid_query",
                ["errors"] = new Dictionary<string, string[]> { [field] = [error] },
            });

    private static IResult Problem(int status, string code) =>
        Results.Problem(statusCode: status, extensions: new Dictionary<string, object?> { ["code"] = code });
}
