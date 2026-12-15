using Microsoft.EntityFrameworkCore;
using Villora.Modules.Commerce.Domain;

namespace Villora.Modules.Commerce.Application;

// ---- Read models (API response shapes; never EF entities) ----

public sealed record SellerSummary(Guid Id, string ShopName, Guid VillageId, Guid SubdistrictId, int ProductCount);

public sealed record ProductView(Guid Id, Guid SellerId, string Name, string Unit, string Category, long PricePaise, bool Available, long Version);

public sealed record OrderItemView(Guid ProductId, string Name, string Unit, long UnitPricePaise, int Quantity, long LineTotalPaise);

public sealed record OrderEventView(string Status, string ActorRole, DateTimeOffset At, string? Note);

/// <summary>
/// An order as seen by one of its three parties. <see cref="DeliveryAddress"/> and <see cref="ContactPhone"/> are
/// filled only for the customer, the order's seller and the assigned agent; other callers never receive the order.
/// </summary>
public sealed record OrderView(
    Guid Id,
    string Status,
    Guid SellerId,
    string ShopName,
    Guid VillageId,
    long SubtotalPaise,
    long TotalPaise,
    long? CommissionPaise,
    string DeliveryAddress,
    string ContactPhone,
    string? Note,
    string? RejectReason,
    string? PaymentMethod,
    long? CollectedPaise,
    bool AssignedToAgent,
    DateTimeOffset PlacedAt,
    DateTimeOffset UpdatedAt,
    long Version,
    IReadOnlyList<OrderItemView> Items,
    IReadOnlyList<OrderEventView> History);

public sealed record CommissionLine(Guid SellerId, string ShopName, int DeliveredOrders, long SalesPaise, long CommissionPaise);

// ---- Commands ----

public sealed record OrderLine(Guid ProductId, int Quantity);

public sealed record PlaceOrder(
    Guid CustomerUserId, Guid SellerId, Guid VillageId, Guid VillageSubdistrictId, IReadOnlyList<OrderLine> Lines,
    string DeliveryAddress, string ContactPhone, string? Note, string IdempotencyKey);

public sealed record ProductInput(string Name, string Unit, string Category, long PricePaise, bool Available);

/// <summary>Why a command was refused. Each maps to one stable API error code.</summary>
public enum CommerceError
{
    None,
    NotFound,
    InvalidInput,
    SellerUnavailable,
    ProductUnavailable,
    TooManyOpenOrders,
    InvalidTransition,
    Conflict,
    AmountMismatch,
}

public sealed record CommerceResult<T>(T? Value, CommerceError Error, string? Field = null);

internal static class Result
{
    public static CommerceResult<T> Ok<T>(T value) => new(value, CommerceError.None);

    public static CommerceResult<T> Fail<T>(CommerceError error, string? field = null) => new(default, error, field);
}

/// <summary>
/// Daily Needs rules: placing orders from current prices, the order state machine, scope checks for customers,
/// sellers and agents, and commission. Callers resolve the actor from a validated session and the village's
/// sub-district from the published geography; this service never trusts client prices, totals or roles.
/// </summary>
public sealed class CommerceService(TimeProvider clock)
{
    public const int MaxLines = 30;
    public const int MaxQuantity = 99;
    public const int MaxOpenOrdersPerCustomer = 5;
    public const long MaxOrderPaise = 50_000_00;
    public const int MaxProductsPerSeller = 500;

    public static long Commission(long subtotalPaise, int basisPoints) =>
        (long)Math.Round(subtotalPaise * (decimal)basisPoints / 10_000m, MidpointRounding.AwayFromZero);

    // ---- Public catalog ----

    public static async Task<IReadOnlyList<SellerSummary>> SellersInSubdistrictAsync(DbContext db, Guid subdistrictId, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(db);
        return await db.Set<Seller>().AsNoTracking()
            .Where(s => s.SubdistrictId == subdistrictId && s.Status == PartnerStatus.Active)
            .OrderBy(s => s.ShopName).ThenBy(s => s.Id)
            .Take(100)
            .Select(s => new SellerSummary(
                s.Id, s.ShopName, s.VillageId, s.SubdistrictId,
                db.Set<Product>().Count(p => p.SellerId == s.Id && p.Available)))
            .ToListAsync(ct);
    }

    public static async Task<Seller?> ActiveSellerAsync(DbContext db, Guid sellerId, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(db);
        return await db.Set<Seller>().AsNoTracking().SingleOrDefaultAsync(s => s.Id == sellerId && s.Status == PartnerStatus.Active, ct);
    }

    public static async Task<IReadOnlyList<ProductView>> ProductsAsync(DbContext db, Guid sellerId, bool availableOnly, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(db);
        var query = db.Set<Product>().AsNoTracking().Where(p => p.SellerId == sellerId);
        if (availableOnly)
        {
            query = query.Where(p => p.Available);
        }

        return await query.OrderBy(p => p.Category).ThenBy(p => p.Name).ThenBy(p => p.Id)
            .Take(MaxProductsPerSeller)
            .Select(p => new ProductView(p.Id, p.SellerId, p.Name, p.Unit, p.Category, p.PricePaise, p.Available, p.Version))
            .ToListAsync(ct);
    }

    // ---- Customer ----

    public async Task<CommerceResult<OrderView>> PlaceAsync(DbContext db, PlaceOrder command, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(command);

        var replay = await db.Set<Order>().AsNoTracking()
            .SingleOrDefaultAsync(o => o.CustomerUserId == command.CustomerUserId && o.IdempotencyKey == command.IdempotencyKey, ct);
        if (replay is not null)
        {
            return Result.Ok(await ViewAsync(db, replay.Id, ct));
        }

        if (command.Lines.Count is 0 or > MaxLines)
        {
            return Result.Fail<OrderView>(CommerceError.InvalidInput, "items");
        }

        if (command.Lines.Any(l => l.Quantity is < 1 or > MaxQuantity) || command.Lines.Select(l => l.ProductId).Distinct().Count() != command.Lines.Count)
        {
            return Result.Fail<OrderView>(CommerceError.InvalidInput, "items");
        }

        var seller = await ActiveSellerAsync(db, command.SellerId, ct);
        if (seller is null || seller.SubdistrictId != command.VillageSubdistrictId)
        {
            return Result.Fail<OrderView>(CommerceError.SellerUnavailable, "sellerId");
        }

        var open = await db.Set<Order>().CountAsync(
            o => o.CustomerUserId == command.CustomerUserId && OrderStatus.Open.Contains(o.Status), ct);
        if (open >= MaxOpenOrdersPerCustomer)
        {
            return Result.Fail<OrderView>(CommerceError.TooManyOpenOrders);
        }

        var ids = command.Lines.Select(l => l.ProductId).ToArray();
        var products = await db.Set<Product>().AsNoTracking()
            .Where(p => ids.Contains(p.Id) && p.SellerId == seller.Id && p.Available)
            .ToDictionaryAsync(p => p.Id, ct);
        if (products.Count != ids.Length)
        {
            return Result.Fail<OrderView>(CommerceError.ProductUnavailable, "items");
        }

        var now = clock.GetUtcNow();
        var order = new Order
        {
            Id = Guid.CreateVersion7(),
            CustomerUserId = command.CustomerUserId,
            SellerId = seller.Id,
            VillageId = command.VillageId,
            SubdistrictId = seller.SubdistrictId,
            Status = OrderStatus.Placed,
            CommissionBasisPoints = seller.CommissionBasisPoints,
            DeliveryAddress = command.DeliveryAddress,
            ContactPhone = command.ContactPhone,
            Note = command.Note,
            IdempotencyKey = command.IdempotencyKey,
            PlacedAt = now,
            UpdatedAt = now,
            Version = 1,
        };
        foreach (var line in command.Lines)
        {
            var p = products[line.ProductId];
            order.Items.Add(new OrderItem
            {
                Id = Guid.CreateVersion7(),
                OrderId = order.Id,
                ProductId = p.Id,
                Name = p.Name,
                Unit = p.Unit,
                UnitPricePaise = p.PricePaise,
                Quantity = line.Quantity,
                LineTotalPaise = p.PricePaise * line.Quantity,
            });
        }

        order.SubtotalPaise = order.Items.Sum(i => i.LineTotalPaise);
        if (order.SubtotalPaise > MaxOrderPaise)
        {
            return Result.Fail<OrderView>(CommerceError.InvalidInput, "items");
        }

        db.Add(order);
        AddEvent(db, order, "customer", command.CustomerUserId, null, now);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // A concurrent retry with the same key won the unique index; return that order.
            db.ChangeTracker.Clear();
            var existing = await db.Set<Order>().AsNoTracking()
                .SingleOrDefaultAsync(o => o.CustomerUserId == command.CustomerUserId && o.IdempotencyKey == command.IdempotencyKey, ct);
            return existing is null
                ? Result.Fail<OrderView>(CommerceError.Conflict)
                : Result.Ok(await ViewAsync(db, existing.Id, ct));
        }

        return Result.Ok(await ViewAsync(db, order.Id, ct));
    }

    public static async Task<IReadOnlyList<OrderView>> CustomerOrdersAsync(DbContext db, Guid customerUserId, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(db);
        var ids = await db.Set<Order>().AsNoTracking().Where(o => o.CustomerUserId == customerUserId)
            .OrderByDescending(o => o.PlacedAt).Select(o => o.Id).Take(50).ToListAsync(ct);
        return await ViewsAsync(db, ids, ct);
    }

    public static async Task<OrderView?> CustomerOrderAsync(DbContext db, Guid customerUserId, Guid orderId, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(db);
        return await db.Set<Order>().AnyAsync(o => o.Id == orderId && o.CustomerUserId == customerUserId, ct)
            ? await ViewAsync(db, orderId, ct)
            : null;
    }

    public Task<CommerceResult<OrderView>> CancelAsync(DbContext db, Guid customerUserId, Guid orderId, CancellationToken ct) =>
        TransitionAsync(db, orderId, o => o.CustomerUserId == customerUserId, OrderStatus.Placed, OrderStatus.Cancelled,
            "customer", customerUserId, null, null, ct);

    // ---- Seller ----

    public static async Task<Seller?> SellerForUserAsync(DbContext db, Guid userId, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(db);
        return await db.Set<Seller>().AsNoTracking().SingleOrDefaultAsync(s => s.UserId == userId && s.Status == PartnerStatus.Active, ct);
    }

    public async Task<CommerceResult<ProductView>> AddProductAsync(DbContext db, Seller seller, ProductInput input, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(seller);
        ArgumentNullException.ThrowIfNull(input);
        if (await db.Set<Product>().CountAsync(p => p.SellerId == seller.Id, ct) >= MaxProductsPerSeller)
        {
            return Result.Fail<ProductView>(CommerceError.InvalidInput, "products");
        }

        var now = clock.GetUtcNow();
        var product = new Product
        {
            Id = Guid.CreateVersion7(),
            SellerId = seller.Id,
            Name = input.Name,
            Unit = input.Unit,
            Category = input.Category,
            PricePaise = input.PricePaise,
            Available = input.Available,
            CreatedAt = now,
            UpdatedAt = now,
            Version = 1,
        };
        db.Add(product);
        await db.SaveChangesAsync(ct);
        return Result.Ok(ToView(product));
    }

    public async Task<CommerceResult<ProductView>> UpdateProductAsync(
        DbContext db, Seller seller, Guid productId, ProductInput input, long expectedVersion, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(seller);
        ArgumentNullException.ThrowIfNull(input);
        var product = await db.Set<Product>().SingleOrDefaultAsync(p => p.Id == productId && p.SellerId == seller.Id, ct);
        if (product is null)
        {
            return Result.Fail<ProductView>(CommerceError.NotFound);
        }

        if (product.Version != expectedVersion)
        {
            return Result.Fail<ProductView>(CommerceError.Conflict);
        }

        product.Name = input.Name;
        product.Unit = input.Unit;
        product.Category = input.Category;
        product.PricePaise = input.PricePaise;
        product.Available = input.Available;
        product.UpdatedAt = clock.GetUtcNow();
        product.Version++;
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result.Fail<ProductView>(CommerceError.Conflict);
        }

        return Result.Ok(ToView(product));
    }

    public static async Task<IReadOnlyList<OrderView>> SellerOrdersAsync(DbContext db, Guid sellerId, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(db);
        var ids = await db.Set<Order>().AsNoTracking().Where(o => o.SellerId == sellerId)
            .OrderByDescending(o => o.PlacedAt).Select(o => o.Id).Take(100).ToListAsync(ct);
        return await ViewsAsync(db, ids, ct);
    }

    public Task<CommerceResult<OrderView>> AcceptAsync(DbContext db, Seller seller, Guid orderId, CancellationToken ct) =>
        TransitionAsync(db, orderId, o => o.SellerId == seller.Id, OrderStatus.Placed, OrderStatus.Accepted,
            "seller", seller.UserId, null, null, ct);

    public Task<CommerceResult<OrderView>> RejectAsync(DbContext db, Seller seller, Guid orderId, string reason, CancellationToken ct) =>
        TransitionAsync(db, orderId, o => o.SellerId == seller.Id, OrderStatus.Placed, OrderStatus.Rejected,
            "seller", seller.UserId, reason, o => o.RejectReason = reason, ct);

    // ---- Delivery agent ----

    public static async Task<DeliveryAgent?> AgentForUserAsync(DbContext db, Guid userId, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(db);
        return await db.Set<DeliveryAgent>().AsNoTracking().SingleOrDefaultAsync(a => a.UserId == userId && a.Status == PartnerStatus.Active, ct);
    }

    /// <summary>Accepted, unclaimed orders in the agent's mandal. The address is withheld until the agent claims.</summary>
    public static async Task<IReadOnlyList<OrderView>> AvailableForAgentAsync(DbContext db, DeliveryAgent agent, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(agent);
        var ids = await db.Set<Order>().AsNoTracking()
            .Where(o => o.SubdistrictId == agent.SubdistrictId && o.Status == OrderStatus.Accepted && o.DeliveryAgentId == null)
            .OrderBy(o => o.PlacedAt).Select(o => o.Id).Take(50).ToListAsync(ct);
        var views = await ViewsAsync(db, ids, ct);
        return views.Select(v => v with { DeliveryAddress = string.Empty, ContactPhone = string.Empty, History = [] }).ToList();
    }

    public static async Task<IReadOnlyList<OrderView>> AgentOrdersAsync(DbContext db, DeliveryAgent agent, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(agent);
        var ids = await db.Set<Order>().AsNoTracking().Where(o => o.DeliveryAgentId == agent.Id)
            .OrderByDescending(o => o.UpdatedAt).Select(o => o.Id).Take(100).ToListAsync(ct);
        return await ViewsAsync(db, ids, ct);
    }

    public Task<CommerceResult<OrderView>> ClaimAsync(DbContext db, DeliveryAgent agent, Guid orderId, CancellationToken ct) =>
        TransitionAsync(db, orderId, o => o.SubdistrictId == agent.SubdistrictId && o.DeliveryAgentId == null,
            OrderStatus.Accepted, OrderStatus.OutForDelivery, "agent", agent.UserId, null, o => o.DeliveryAgentId = agent.Id, ct);

    public async Task<CommerceResult<OrderView>> DeliverAsync(
        DbContext db, DeliveryAgent agent, Guid orderId, string method, long collectedPaise, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(agent);
        if (method is not (PaymentMethod.Cash or PaymentMethod.Upi))
        {
            return Result.Fail<OrderView>(CommerceError.InvalidInput, "method");
        }

        var subtotal = await db.Set<Order>().Where(o => o.Id == orderId && o.DeliveryAgentId == agent.Id)
            .Select(o => (long?)o.SubtotalPaise).SingleOrDefaultAsync(ct);
        if (subtotal is not null && collectedPaise != subtotal)
        {
            return Result.Fail<OrderView>(CommerceError.AmountMismatch, "collectedPaise");
        }

        var now = clock.GetUtcNow();
        return await TransitionAsync(db, orderId, o => o.DeliveryAgentId == agent.Id, OrderStatus.OutForDelivery, OrderStatus.Delivered,
            "agent", agent.UserId, method, o =>
            {
                o.PaymentMethod = method;
                o.CollectedPaise = collectedPaise;
                o.CommissionPaise = Commission(o.SubtotalPaise, o.CommissionBasisPoints);
                o.DeliveredAt = now;
            }, ct);
    }

    // ---- Operator report ----

    public static async Task<IReadOnlyList<CommissionLine>> CommissionReportAsync(
        DbContext db, DateTimeOffset since, DateTimeOffset until, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(db);
        return await (
                from o in db.Set<Order>().AsNoTracking()
                join s in db.Set<Seller>().AsNoTracking() on o.SellerId equals s.Id
                where o.Status == OrderStatus.Delivered && o.DeliveredAt >= since && o.DeliveredAt < until
                group new { o, s } by new { s.Id, s.ShopName } into g
                select new CommissionLine(
                    g.Key.Id, g.Key.ShopName, g.Count(), g.Sum(x => x.o.SubtotalPaise), g.Sum(x => x.o.CommissionPaise ?? 0)))
            .OrderBy(l => l.ShopName)
            .ToListAsync(ct);
    }

    // ---- Shared ----

    private async Task<CommerceResult<OrderView>> TransitionAsync(
        DbContext db, Guid orderId, Func<Order, bool> inScope, string from, string to, string actorRole, Guid actorUserId,
        string? note, Action<Order>? apply, CancellationToken ct)
    {
        var order = await db.Set<Order>().SingleOrDefaultAsync(o => o.Id == orderId, ct);
        if (order is null || !inScope(order))
        {
            return Result.Fail<OrderView>(CommerceError.NotFound);
        }

        if (order.Status != from)
        {
            return Result.Fail<OrderView>(CommerceError.InvalidTransition);
        }

        var now = clock.GetUtcNow();
        order.Status = to;
        order.UpdatedAt = now;
        order.Version++;
        apply?.Invoke(order);
        AddEvent(db, order, actorRole, actorUserId, note, now);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Another party changed the order first (for example, two agents claiming it).
            db.ChangeTracker.Clear();
            return Result.Fail<OrderView>(CommerceError.Conflict);
        }

        return Result.Ok(await ViewAsync(db, order.Id, ct));
    }

    private static void AddEvent(DbContext db, Order order, string actorRole, Guid actorUserId, string? note, DateTimeOffset at) =>
        db.Add(new OrderEvent
        {
            Id = Guid.CreateVersion7(),
            OrderId = order.Id,
            Status = order.Status,
            ActorRole = actorRole,
            ActorUserId = actorUserId,
            At = at,
            Note = note,
        });

    private static async Task<OrderView> ViewAsync(DbContext db, Guid orderId, CancellationToken ct) =>
        (await ViewsAsync(db, [orderId], ct)).Single();

    private static async Task<IReadOnlyList<OrderView>> ViewsAsync(DbContext db, List<Guid> ids, CancellationToken ct)
    {
        if (ids.Count == 0)
        {
            return [];
        }

        var idArray = ids.ToArray();
        var orders = await (
                from o in db.Set<Order>().AsNoTracking()
                join s in db.Set<Seller>().AsNoTracking() on o.SellerId equals s.Id
                where idArray.Contains(o.Id)
                select new { Order = o, s.ShopName })
            .ToListAsync(ct);
        var items = await db.Set<OrderItem>().AsNoTracking().Where(i => idArray.Contains(i.OrderId)).ToListAsync(ct);
        var events = await db.Set<OrderEvent>().AsNoTracking().Where(e => idArray.Contains(e.OrderId)).OrderBy(e => e.At).ToListAsync(ct);
        var byId = orders.ToDictionary(x => x.Order.Id);
        return ids.Where(byId.ContainsKey).Select(id =>
        {
            var o = byId[id].Order;
            return new OrderView(
                o.Id, o.Status, o.SellerId, byId[id].ShopName, o.VillageId, o.SubtotalPaise, o.SubtotalPaise, o.CommissionPaise,
                o.DeliveryAddress, o.ContactPhone, o.Note, o.RejectReason, o.PaymentMethod, o.CollectedPaise,
                o.DeliveryAgentId is not null, o.PlacedAt, o.UpdatedAt, o.Version,
                items.Where(i => i.OrderId == id).OrderBy(i => i.Name)
                    .Select(i => new OrderItemView(i.ProductId, i.Name, i.Unit, i.UnitPricePaise, i.Quantity, i.LineTotalPaise)).ToList(),
                events.Where(e => e.OrderId == id).Select(e => new OrderEventView(e.Status, e.ActorRole, e.At, e.Note)).ToList());
        }).ToList();
    }

    private static ProductView ToView(Product p) =>
        new(p.Id, p.SellerId, p.Name, p.Unit, p.Category, p.PricePaise, p.Available, p.Version);
}
