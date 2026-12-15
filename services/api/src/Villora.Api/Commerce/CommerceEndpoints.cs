using System.Text.Json.Serialization;
using Villora.Api.Hosting;
using Villora.Api.Identity;
using Villora.Api.Persistence;
using Villora.Modules.Commerce.Application;
using Villora.Modules.Commerce.Domain;
using Villora.Modules.Geography.Reading;
using Villora.Modules.Identity.Application;

namespace Villora.Api.Commerce;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record OrderLineRequest(Guid ProductId, int Quantity);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record PlaceOrderRequest(
    Guid SellerId, Guid VillageId, IReadOnlyList<OrderLineRequest>? Items, string? DeliveryAddress, string? ContactPhone, string? Note);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ProductRequest(string? Name, string? Unit, string? Category, long PricePaise, bool Available, long? Version);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record RejectOrderRequest(string? Reason);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record DeliverOrderRequest(string? Method, long CollectedPaise);

public sealed record SellerProfile(Guid Id, string ShopName, Guid VillageId, int CommissionBasisPoints);

public sealed record AgentProfile(Guid Id, string DisplayName, Guid SubdistrictId);

public sealed record ItemsResponse<T>(IReadOnlyList<T> Items);

/// <summary>
/// Daily Needs (spec daily-needs-orders). Catalog reads are public but limited to the published mandals. Customer,
/// seller and agent operations resolve the actor from the session and re-check the seller or agent record on every
/// request; nothing about roles, prices or totals is taken from the client.
/// </summary>
public static class CommerceEndpoints
{
    public const string IdempotencyHeader = "Idempotency-Key";

    public static IEndpointRouteBuilder MapCommerceEndpoints(this IEndpointRouteBuilder v1)
    {
        var catalog = v1.MapGroup("/daily-needs").WithTags("Daily Needs").RequireRateLimiting(RateLimitingSetup.GeographyBrowse);
        catalog.MapGet("/sellers", ListSellersAsync).WithName("ListSellers")
            .WithSummary("Active sellers serving the chosen village's mandal")
            .Produces<ItemsResponse<SellerSummary>>().ProducesProblem(400).ProducesProblem(404);
        catalog.MapGet("/sellers/{sellerId:guid}/products", ListProductsAsync).WithName("ListSellerProducts")
            .WithSummary("Available products of one seller").Produces<ItemsResponse<ProductView>>().ProducesProblem(404);

        var orders = v1.MapGroup("/orders").WithTags("Daily Needs").RequireRateLimiting(RateLimitingSetup.CommerceWrite);
        orders.MapPost("/", PlaceOrderAsync).WithName("PlaceOrder")
            .WithSummary("Place an order request (needs an Idempotency-Key header)")
            .Produces<OrderView>(StatusCodes.Status201Created).ProducesProblem(400).ProducesProblem(401).ProducesProblem(409).ProducesProblem(422);
        orders.MapGet("/", MyOrdersAsync).WithName("ListMyOrders").Produces<ItemsResponse<OrderView>>().ProducesProblem(401);
        orders.MapGet("/{orderId:guid}", MyOrderAsync).WithName("GetMyOrder").Produces<OrderView>().ProducesProblem(401).ProducesProblem(404);
        orders.MapPost("/{orderId:guid}/cancel", CancelOrderAsync).WithName("CancelMyOrder")
            .Produces<OrderView>().ProducesProblem(401).ProducesProblem(404).ProducesProblem(409);

        var seller = v1.MapGroup("/seller").WithTags("Seller").RequireRateLimiting(RateLimitingSetup.CommerceWrite);
        seller.MapGet("/me", SellerMeAsync).WithName("GetSellerProfile").Produces<SellerProfile>().ProducesProblem(401).ProducesProblem(403);
        seller.MapGet("/products", SellerProductsAsync).WithName("ListOwnProducts").Produces<ItemsResponse<ProductView>>().ProducesProblem(401).ProducesProblem(403);
        seller.MapPost("/products", AddProductAsync).WithName("AddProduct")
            .Produces<ProductView>(StatusCodes.Status201Created).ProducesProblem(401).ProducesProblem(403).ProducesProblem(422);
        seller.MapPut("/products/{productId:guid}", UpdateProductAsync).WithName("UpdateProduct")
            .Produces<ProductView>().ProducesProblem(401).ProducesProblem(403).ProducesProblem(404).ProducesProblem(409).ProducesProblem(422);
        seller.MapGet("/orders", SellerOrdersAsync).WithName("ListShopOrders").Produces<ItemsResponse<OrderView>>().ProducesProblem(401).ProducesProblem(403);
        seller.MapPost("/orders/{orderId:guid}/accept", AcceptOrderAsync).WithName("AcceptOrder")
            .Produces<OrderView>().ProducesProblem(401).ProducesProblem(403).ProducesProblem(404).ProducesProblem(409);
        seller.MapPost("/orders/{orderId:guid}/reject", RejectOrderAsync).WithName("RejectOrder")
            .Produces<OrderView>().ProducesProblem(401).ProducesProblem(403).ProducesProblem(404).ProducesProblem(409).ProducesProblem(422);

        var agent = v1.MapGroup("/agent").WithTags("Delivery").RequireRateLimiting(RateLimitingSetup.CommerceWrite);
        agent.MapGet("/me", AgentMeAsync).WithName("GetAgentProfile").Produces<AgentProfile>().ProducesProblem(401).ProducesProblem(403);
        agent.MapGet("/orders/available", AvailableOrdersAsync).WithName("ListAvailableDeliveries")
            .WithSummary("Accepted orders in the agent's mandal that nobody has claimed (no address until claimed)")
            .Produces<ItemsResponse<OrderView>>().ProducesProblem(401).ProducesProblem(403);
        agent.MapGet("/orders", AgentOrdersAsync).WithName("ListMyDeliveries").Produces<ItemsResponse<OrderView>>().ProducesProblem(401).ProducesProblem(403);
        agent.MapPost("/orders/{orderId:guid}/claim", ClaimOrderAsync).WithName("ClaimDelivery")
            .Produces<OrderView>().ProducesProblem(401).ProducesProblem(403).ProducesProblem(404).ProducesProblem(409);
        agent.MapPost("/orders/{orderId:guid}/deliver", DeliverOrderAsync).WithName("CompleteDelivery")
            .WithSummary("Mark delivered and record the cash or UPI amount collected (must equal the order total)")
            .Produces<OrderView>().ProducesProblem(401).ProducesProblem(403).ProducesProblem(404).ProducesProblem(409).ProducesProblem(422);

        return v1;
    }

    // ---- Catalog ----

    private static async Task<IResult> ListSellersAsync(Guid? villageId, VilloraDbContext db, PublicationScope scope, CancellationToken ct)
    {
        if (villageId is null)
        {
            return Invalid("villageId", "required", StatusCodes.Status400BadRequest);
        }

        var village = await GeographyReader.GetVillageAsync(db, scope, villageId.Value, "en", ct);
        return village is null
            ? NotFound()
            : TypedResults.Ok(new ItemsResponse<SellerSummary>(await CommerceService.SellersInSubdistrictAsync(db, village.Subdistrict.Id, ct)));
    }

    private static async Task<IResult> ListProductsAsync(Guid sellerId, VilloraDbContext db, PublicationScope scope, CancellationToken ct)
    {
        var seller = await CommerceService.ActiveSellerAsync(db, sellerId, ct);
        if (seller is null || await GeographyReader.GetVillageAsync(db, scope, seller.VillageId, "en", ct) is null)
        {
            return NotFound();
        }

        return TypedResults.Ok(new ItemsResponse<ProductView>(await CommerceService.ProductsAsync(db, sellerId, availableOnly: true, ct)));
    }

    // ---- Customer ----

    private static async Task<IResult> PlaceOrderAsync(
        PlaceOrderRequest request, HttpContext http, VilloraDbContext db, SessionService sessions, CsrfProtection csrf,
        PublicationScope scope, CommerceService commerce, CancellationToken ct)
    {
        var auth = await SessionAuthentication.AuthenticateAsync(http, db, sessions, csrf, ct);
        if (auth.Problem is not null)
        {
            return auth.Problem;
        }

        var key = http.Request.Headers[IdempotencyHeader].ToString();
        if (key.Length is < 16 or > 128 || !key.All(c => c is > ' ' and <= '~'))
        {
            return Invalid(IdempotencyHeader, "required_16_to_128_ascii", StatusCodes.Status400BadRequest);
        }

        var address = Text(request.DeliveryAddress);
        if (address.Length is < 5 or > 300)
        {
            return Invalid("deliveryAddress", "length_5_to_300");
        }

        if (!IndianMobileNumber.TryNormalize(request.ContactPhone, out var phone))
        {
            return Invalid("contactPhone", "invalid_indian_mobile");
        }

        var note = Text(request.Note);
        if (note.Length > 300)
        {
            return Invalid("note", "too_long");
        }

        var village = await GeographyReader.GetVillageAsync(db, scope, request.VillageId, "en", ct);
        if (village is null)
        {
            return Invalid("villageId", "not_found");
        }

        var lines = (request.Items ?? []).Select(i => new OrderLine(i.ProductId, i.Quantity)).ToList();
        var result = await commerce.PlaceAsync(db, new PlaceOrder(
            auth.Actor!.UserId, request.SellerId, village.Id, village.Subdistrict.Id, lines, address, phone,
            note.Length == 0 ? null : note, key), ct);
        return result.Value is null ? Failure(result) : TypedResults.Created($"/api/v1/orders/{result.Value.Id}", result.Value);
    }

    private static async Task<IResult> MyOrdersAsync(HttpContext http, VilloraDbContext db, SessionService sessions, CsrfProtection csrf, CancellationToken ct)
    {
        var auth = await SessionAuthentication.AuthenticateAsync(http, db, sessions, csrf, ct);
        return auth.Problem ?? TypedResults.Ok(new ItemsResponse<OrderView>(await CommerceService.CustomerOrdersAsync(db, auth.Actor!.UserId, ct)));
    }

    private static async Task<IResult> MyOrderAsync(
        Guid orderId, HttpContext http, VilloraDbContext db, SessionService sessions, CsrfProtection csrf, CancellationToken ct)
    {
        var auth = await SessionAuthentication.AuthenticateAsync(http, db, sessions, csrf, ct);
        if (auth.Problem is not null)
        {
            return auth.Problem;
        }

        var order = await CommerceService.CustomerOrderAsync(db, auth.Actor!.UserId, orderId, ct);
        return order is null ? NotFound() : TypedResults.Ok(order);
    }

    private static async Task<IResult> CancelOrderAsync(
        Guid orderId, HttpContext http, VilloraDbContext db, SessionService sessions, CsrfProtection csrf, CommerceService commerce,
        CancellationToken ct)
    {
        var auth = await SessionAuthentication.AuthenticateAsync(http, db, sessions, csrf, ct);
        return auth.Problem ?? Outcome(await commerce.CancelAsync(db, auth.Actor!.UserId, orderId, ct));
    }

    // ---- Seller ----

    private sealed record SellerContext(Seller? Seller, IResult? Problem);

    private static async Task<SellerContext> SellerAsync(HttpContext http, VilloraDbContext db, SessionService sessions, CsrfProtection csrf, CancellationToken ct)
    {
        var auth = await SessionAuthentication.AuthenticateAsync(http, db, sessions, csrf, ct);
        if (auth.Problem is not null)
        {
            return new SellerContext(null, auth.Problem);
        }

        var seller = await CommerceService.SellerForUserAsync(db, auth.Actor!.UserId, ct);
        return seller is null
            ? new SellerContext(null, AuthEndpoints.Problem(StatusCodes.Status403Forbidden, "not_a_seller"))
            : new SellerContext(seller, null);
    }

    private static async Task<IResult> SellerMeAsync(HttpContext http, VilloraDbContext db, SessionService sessions, CsrfProtection csrf, CancellationToken ct)
    {
        var s = await SellerAsync(http, db, sessions, csrf, ct);
        return s.Problem ?? TypedResults.Ok(new SellerProfile(s.Seller!.Id, s.Seller.ShopName, s.Seller.VillageId, s.Seller.CommissionBasisPoints));
    }

    private static async Task<IResult> SellerProductsAsync(HttpContext http, VilloraDbContext db, SessionService sessions, CsrfProtection csrf, CancellationToken ct)
    {
        var s = await SellerAsync(http, db, sessions, csrf, ct);
        return s.Problem ?? TypedResults.Ok(new ItemsResponse<ProductView>(await CommerceService.ProductsAsync(db, s.Seller!.Id, availableOnly: false, ct)));
    }

    private static async Task<IResult> AddProductAsync(
        ProductRequest request, HttpContext http, VilloraDbContext db, SessionService sessions, CsrfProtection csrf, CommerceService commerce,
        CancellationToken ct)
    {
        var s = await SellerAsync(http, db, sessions, csrf, ct);
        if (s.Problem is not null)
        {
            return s.Problem;
        }

        var (input, problem) = ValidateProduct(request);
        if (problem is not null)
        {
            return problem;
        }

        var result = await commerce.AddProductAsync(db, s.Seller!, input!, ct);
        return result.Value is null ? Failure(result) : TypedResults.Created($"/api/v1/seller/products/{result.Value.Id}", result.Value);
    }

    private static async Task<IResult> UpdateProductAsync(
        Guid productId, ProductRequest request, HttpContext http, VilloraDbContext db, SessionService sessions, CsrfProtection csrf,
        CommerceService commerce, CancellationToken ct)
    {
        var s = await SellerAsync(http, db, sessions, csrf, ct);
        if (s.Problem is not null)
        {
            return s.Problem;
        }

        var (input, problem) = ValidateProduct(request);
        if (problem is not null)
        {
            return problem;
        }

        if (request.Version is null)
        {
            return Invalid("version", "required");
        }

        return Outcome(await commerce.UpdateProductAsync(db, s.Seller!, productId, input!, request.Version.Value, ct));
    }

    private static async Task<IResult> SellerOrdersAsync(HttpContext http, VilloraDbContext db, SessionService sessions, CsrfProtection csrf, CancellationToken ct)
    {
        var s = await SellerAsync(http, db, sessions, csrf, ct);
        return s.Problem ?? TypedResults.Ok(new ItemsResponse<OrderView>(await CommerceService.SellerOrdersAsync(db, s.Seller!.Id, ct)));
    }

    private static async Task<IResult> AcceptOrderAsync(
        Guid orderId, HttpContext http, VilloraDbContext db, SessionService sessions, CsrfProtection csrf, CommerceService commerce,
        CancellationToken ct)
    {
        var s = await SellerAsync(http, db, sessions, csrf, ct);
        return s.Problem ?? Outcome(await commerce.AcceptAsync(db, s.Seller!, orderId, ct));
    }

    private static async Task<IResult> RejectOrderAsync(
        Guid orderId, RejectOrderRequest request, HttpContext http, VilloraDbContext db, SessionService sessions, CsrfProtection csrf,
        CommerceService commerce, CancellationToken ct)
    {
        var s = await SellerAsync(http, db, sessions, csrf, ct);
        if (s.Problem is not null)
        {
            return s.Problem;
        }

        var reason = Text(request.Reason);
        return reason.Length is < 3 or > 300
            ? Invalid("reason", "length_3_to_300")
            : Outcome(await commerce.RejectAsync(db, s.Seller!, orderId, reason, ct));
    }

    // ---- Agent ----

    private sealed record AgentContext(DeliveryAgent? Agent, IResult? Problem);

    private static async Task<AgentContext> AgentAsync(HttpContext http, VilloraDbContext db, SessionService sessions, CsrfProtection csrf, CancellationToken ct)
    {
        var auth = await SessionAuthentication.AuthenticateAsync(http, db, sessions, csrf, ct);
        if (auth.Problem is not null)
        {
            return new AgentContext(null, auth.Problem);
        }

        var agent = await CommerceService.AgentForUserAsync(db, auth.Actor!.UserId, ct);
        return agent is null
            ? new AgentContext(null, AuthEndpoints.Problem(StatusCodes.Status403Forbidden, "not_an_agent"))
            : new AgentContext(agent, null);
    }

    private static async Task<IResult> AgentMeAsync(HttpContext http, VilloraDbContext db, SessionService sessions, CsrfProtection csrf, CancellationToken ct)
    {
        var a = await AgentAsync(http, db, sessions, csrf, ct);
        return a.Problem ?? TypedResults.Ok(new AgentProfile(a.Agent!.Id, a.Agent.DisplayName, a.Agent.SubdistrictId));
    }

    private static async Task<IResult> AvailableOrdersAsync(HttpContext http, VilloraDbContext db, SessionService sessions, CsrfProtection csrf, CancellationToken ct)
    {
        var a = await AgentAsync(http, db, sessions, csrf, ct);
        return a.Problem ?? TypedResults.Ok(new ItemsResponse<OrderView>(await CommerceService.AvailableForAgentAsync(db, a.Agent!, ct)));
    }

    private static async Task<IResult> AgentOrdersAsync(HttpContext http, VilloraDbContext db, SessionService sessions, CsrfProtection csrf, CancellationToken ct)
    {
        var a = await AgentAsync(http, db, sessions, csrf, ct);
        return a.Problem ?? TypedResults.Ok(new ItemsResponse<OrderView>(await CommerceService.AgentOrdersAsync(db, a.Agent!, ct)));
    }

    private static async Task<IResult> ClaimOrderAsync(
        Guid orderId, HttpContext http, VilloraDbContext db, SessionService sessions, CsrfProtection csrf, CommerceService commerce,
        CancellationToken ct)
    {
        var a = await AgentAsync(http, db, sessions, csrf, ct);
        return a.Problem ?? Outcome(await commerce.ClaimAsync(db, a.Agent!, orderId, ct));
    }

    private static async Task<IResult> DeliverOrderAsync(
        Guid orderId, DeliverOrderRequest request, HttpContext http, VilloraDbContext db, SessionService sessions, CsrfProtection csrf,
        CommerceService commerce, CancellationToken ct)
    {
        var a = await AgentAsync(http, db, sessions, csrf, ct);
        return a.Problem ?? Outcome(await commerce.DeliverAsync(db, a.Agent!, orderId, request.Method ?? string.Empty, request.CollectedPaise, ct));
    }

    // ---- Helpers ----

    private static (ProductInput? Input, IResult? Problem) ValidateProduct(ProductRequest request)
    {
        var name = Text(request.Name);
        var unit = Text(request.Unit);
        var category = Text(request.Category);
        if (name.Length is < 2 or > 80)
        {
            return (null, Invalid("name", "length_2_to_80"));
        }

        if (unit.Length is < 1 or > 30)
        {
            return (null, Invalid("unit", "length_1_to_30"));
        }

        if (!ProductCategories.All.Contains(category))
        {
            return (null, Invalid("category", "unknown"));
        }

        return request.PricePaise is < 1 or > 10_000_000
            ? (null, Invalid("pricePaise", "out_of_range"))
            : (new ProductInput(name, unit, category, request.PricePaise, request.Available), null);
    }

    private static string Text(string? value) => (value ?? string.Empty).Trim();

    private static IResult Outcome(CommerceResult<OrderView> result) => result.Value is null ? Failure(result) : TypedResults.Ok(result.Value);

    private static IResult Outcome(CommerceResult<ProductView> result) => result.Value is null ? Failure(result) : TypedResults.Ok(result.Value);

    private static IResult Failure<T>(CommerceResult<T> result) => result.Error switch
    {
        CommerceError.NotFound => NotFound(),
        CommerceError.InvalidInput => Invalid(result.Field ?? "request", "invalid"),
        CommerceError.SellerUnavailable => Invalid(result.Field ?? "sellerId", "seller_unavailable"),
        CommerceError.ProductUnavailable => Invalid(result.Field ?? "items", "product_unavailable"),
        CommerceError.AmountMismatch => Invalid(result.Field ?? "collectedPaise", "must_equal_order_total"),
        CommerceError.TooManyOpenOrders => AuthEndpoints.Problem(StatusCodes.Status409Conflict, "too_many_open_orders"),
        CommerceError.InvalidTransition => AuthEndpoints.Problem(StatusCodes.Status409Conflict, "invalid_transition"),
        CommerceError.Conflict => AuthEndpoints.Problem(StatusCodes.Status409Conflict, "order_changed"),
        _ => AuthEndpoints.Problem(StatusCodes.Status500InternalServerError, "internal_error"),
    };

    private static IResult NotFound() => AuthEndpoints.Problem(StatusCodes.Status404NotFound, "not_found");

    private static IResult Invalid(string field, string error, int status = StatusCodes.Status422UnprocessableEntity) =>
        Results.Problem(
            statusCode: status,
            extensions: new Dictionary<string, object?>
            {
                ["code"] = status == StatusCodes.Status400BadRequest ? "invalid_query" : "validation_failed",
                ["errors"] = new Dictionary<string, string[]> { [field] = [error] },
            });
}
