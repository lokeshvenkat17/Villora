namespace Villora.Modules.Commerce.Domain;

public static class PartnerStatus
{
    public const string Active = "active";
    public const string Suspended = "suspended";
}

/// <summary>A registered shop. Created by an operator, never by self-registration.</summary>
public sealed class Seller
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string ShopName { get; set; } = string.Empty;
    public Guid VillageId { get; set; }
    public Guid SubdistrictId { get; set; }

    /// <summary>Villora's commission in basis points (500 = 5%).</summary>
    public int CommissionBasisPoints { get; set; }

    public string Status { get; set; } = PartnerStatus.Active;
    public DateTimeOffset CreatedAt { get; set; }
}

/// <summary>A registered delivery agent serving one mandal (sub-district).</summary>
public sealed class DeliveryAgent
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public Guid SubdistrictId { get; set; }
    public string Status { get; set; } = PartnerStatus.Active;
    public DateTimeOffset CreatedAt { get; set; }
}

public static class ProductCategories
{
    public static readonly string[] All = ["groceries", "vegetables", "fruits", "dairy", "household", "other"];
}

public sealed class Product
{
    public Guid Id { get; set; }
    public Guid SellerId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public string Category { get; set; } = "other";
    public long PricePaise { get; set; }
    public bool Available { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public long Version { get; set; }
}

public static class OrderStatus
{
    public const string Placed = "placed";
    public const string Accepted = "accepted";
    public const string Rejected = "rejected";
    public const string Cancelled = "cancelled";
    public const string OutForDelivery = "out_for_delivery";
    public const string Delivered = "delivered";

    public static readonly string[] Open = [Placed, Accepted, OutForDelivery];
}

public static class PaymentMethod
{
    public const string Cash = "cash";
    public const string Upi = "upi";
}

/// <summary>
/// An order request to one seller. Prices, the commission rate and product names are copied in when the order is
/// placed, so later edits to products or rates never change it. The address and contact phone are private to the
/// customer, the seller and the assigned agent.
/// </summary>
public sealed class Order
{
    public Guid Id { get; set; }
    public Guid CustomerUserId { get; set; }
    public Guid SellerId { get; set; }
    public Guid VillageId { get; set; }
    public Guid SubdistrictId { get; set; }
    public string Status { get; set; } = OrderStatus.Placed;
    public long SubtotalPaise { get; set; }
    public int CommissionBasisPoints { get; set; }
    public long? CommissionPaise { get; set; }
    public Guid? DeliveryAgentId { get; set; }
    public string DeliveryAddress { get; set; } = string.Empty;
    public string ContactPhone { get; set; } = string.Empty;
    public string? Note { get; set; }
    public string? RejectReason { get; set; }
    public string? PaymentMethod { get; set; }
    public long? CollectedPaise { get; set; }
    public string IdempotencyKey { get; set; } = string.Empty;
    public DateTimeOffset PlacedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? DeliveredAt { get; set; }
    public long Version { get; set; }
    public List<OrderItem> Items { get; set; } = [];
}

public sealed class OrderItem
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public Guid ProductId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public long UnitPricePaise { get; set; }
    public int Quantity { get; set; }
    public long LineTotalPaise { get; set; }
}

/// <summary>Append-only status history of an order.</summary>
public sealed class OrderEvent
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string ActorRole { get; set; } = string.Empty;
    public Guid ActorUserId { get; set; }
    public DateTimeOffset At { get; set; }
    public string? Note { get; set; }
}
