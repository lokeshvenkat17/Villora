using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Villora.Modules.Commerce.Domain;

namespace Villora.Modules.Commerce.Infrastructure;

internal static class CommerceSchema
{
    public const string Name = "commerce";
}

internal sealed class SellerConfiguration : IEntityTypeConfiguration<Seller>
{
    public void Configure(EntityTypeBuilder<Seller> b)
    {
        b.ToTable("sellers", CommerceSchema.Name, t =>
        {
            t.HasCheckConstraint("ck_sellers_status", "status IN ('active', 'suspended')");
            t.HasCheckConstraint("ck_sellers_commission", "commission_basis_points BETWEEN 0 AND 5000");
        });
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        b.Property(x => x.UserId).HasColumnName("user_id");
        b.Property(x => x.ShopName).HasColumnName("shop_name").HasMaxLength(120).IsRequired();
        b.Property(x => x.VillageId).HasColumnName("village_id");
        b.Property(x => x.SubdistrictId).HasColumnName("subdistrict_id");
        b.Property(x => x.CommissionBasisPoints).HasColumnName("commission_basis_points");
        b.Property(x => x.Status).HasColumnName("status").HasMaxLength(16).IsRequired();
        b.Property(x => x.CreatedAt).HasColumnName("created_at");
        b.HasIndex(x => x.UserId).IsUnique();
        b.HasIndex(x => new { x.SubdistrictId, x.Status });
    }
}

internal sealed class DeliveryAgentConfiguration : IEntityTypeConfiguration<DeliveryAgent>
{
    public void Configure(EntityTypeBuilder<DeliveryAgent> b)
    {
        b.ToTable("delivery_agents", CommerceSchema.Name, t =>
            t.HasCheckConstraint("ck_delivery_agents_status", "status IN ('active', 'suspended')"));
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        b.Property(x => x.UserId).HasColumnName("user_id");
        b.Property(x => x.DisplayName).HasColumnName("display_name").HasMaxLength(120).IsRequired();
        b.Property(x => x.SubdistrictId).HasColumnName("subdistrict_id");
        b.Property(x => x.Status).HasColumnName("status").HasMaxLength(16).IsRequired();
        b.Property(x => x.CreatedAt).HasColumnName("created_at");
        b.HasIndex(x => x.UserId).IsUnique();
    }
}

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> b)
    {
        b.ToTable("products", CommerceSchema.Name, t =>
            t.HasCheckConstraint("ck_products_price", "price_paise > 0 AND price_paise <= 10000000"));
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        b.Property(x => x.SellerId).HasColumnName("seller_id");
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(80).IsRequired();
        b.Property(x => x.Unit).HasColumnName("unit").HasMaxLength(30).IsRequired();
        b.Property(x => x.Category).HasColumnName("category").HasMaxLength(16).IsRequired();
        b.Property(x => x.PricePaise).HasColumnName("price_paise");
        b.Property(x => x.Available).HasColumnName("available");
        b.Property(x => x.CreatedAt).HasColumnName("created_at");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        b.Property(x => x.Version).HasColumnName("version").IsConcurrencyToken();
        b.HasOne<Seller>().WithMany().HasForeignKey(x => x.SellerId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.SellerId, x.Name });
    }
}

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> b)
    {
        b.ToTable("orders", CommerceSchema.Name, t =>
        {
            t.HasCheckConstraint(
                "ck_orders_status", "status IN ('placed', 'accepted', 'rejected', 'cancelled', 'out_for_delivery', 'delivered')");
            t.HasCheckConstraint("ck_orders_payment_method", "payment_method IS NULL OR payment_method IN ('cash', 'upi')");
            // A delivered order always has its payment and commission recorded.
            t.HasCheckConstraint(
                "ck_orders_delivered_paid",
                "status <> 'delivered' OR (payment_method IS NOT NULL AND collected_paise IS NOT NULL AND commission_paise IS NOT NULL AND delivery_agent_id IS NOT NULL)");
        });
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        b.Property(x => x.CustomerUserId).HasColumnName("customer_user_id");
        b.Property(x => x.SellerId).HasColumnName("seller_id");
        b.Property(x => x.VillageId).HasColumnName("village_id");
        b.Property(x => x.SubdistrictId).HasColumnName("subdistrict_id");
        b.Property(x => x.Status).HasColumnName("status").HasMaxLength(20).IsRequired();
        b.Property(x => x.SubtotalPaise).HasColumnName("subtotal_paise");
        b.Property(x => x.CommissionBasisPoints).HasColumnName("commission_basis_points");
        b.Property(x => x.CommissionPaise).HasColumnName("commission_paise");
        b.Property(x => x.DeliveryAgentId).HasColumnName("delivery_agent_id");
        b.Property(x => x.DeliveryAddress).HasColumnName("delivery_address").HasMaxLength(300).IsRequired();
        b.Property(x => x.ContactPhone).HasColumnName("contact_phone").HasMaxLength(16).IsRequired();
        b.Property(x => x.Note).HasColumnName("note").HasMaxLength(300);
        b.Property(x => x.RejectReason).HasColumnName("reject_reason").HasMaxLength(300);
        b.Property(x => x.PaymentMethod).HasColumnName("payment_method").HasMaxLength(8);
        b.Property(x => x.CollectedPaise).HasColumnName("collected_paise");
        b.Property(x => x.IdempotencyKey).HasColumnName("idempotency_key").HasMaxLength(128).IsRequired();
        b.Property(x => x.PlacedAt).HasColumnName("placed_at");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        b.Property(x => x.DeliveredAt).HasColumnName("delivered_at");
        b.Property(x => x.Version).HasColumnName("version").IsConcurrencyToken();
        b.HasOne<Seller>().WithMany().HasForeignKey(x => x.SellerId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<DeliveryAgent>().WithMany().HasForeignKey(x => x.DeliveryAgentId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(x => x.Items).WithOne().HasForeignKey(i => i.OrderId).OnDelete(DeleteBehavior.Restrict);
        // A retried "place order" request returns the first order instead of creating another.
        b.HasIndex(x => new { x.CustomerUserId, x.IdempotencyKey }).IsUnique();
        b.HasIndex(x => new { x.SellerId, x.Status, x.PlacedAt });
        b.HasIndex(x => new { x.SubdistrictId, x.Status, x.PlacedAt });
        b.HasIndex(x => new { x.DeliveryAgentId, x.Status });
    }
}

internal sealed class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> b)
    {
        b.ToTable("order_items", CommerceSchema.Name, t => t.HasCheckConstraint("ck_order_items_quantity", "quantity BETWEEN 1 AND 99"));
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        b.Property(x => x.OrderId).HasColumnName("order_id");
        b.Property(x => x.ProductId).HasColumnName("product_id");
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(80).IsRequired();
        b.Property(x => x.Unit).HasColumnName("unit").HasMaxLength(30).IsRequired();
        b.Property(x => x.UnitPricePaise).HasColumnName("unit_price_paise");
        b.Property(x => x.Quantity).HasColumnName("quantity");
        b.Property(x => x.LineTotalPaise).HasColumnName("line_total_paise");
        b.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class OrderEventConfiguration : IEntityTypeConfiguration<OrderEvent>
{
    public void Configure(EntityTypeBuilder<OrderEvent> b)
    {
        b.ToTable("order_events", CommerceSchema.Name);
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        b.Property(x => x.OrderId).HasColumnName("order_id");
        b.Property(x => x.Status).HasColumnName("status").HasMaxLength(20).IsRequired();
        b.Property(x => x.ActorRole).HasColumnName("actor_role").HasMaxLength(16).IsRequired();
        b.Property(x => x.ActorUserId).HasColumnName("actor_user_id");
        b.Property(x => x.At).HasColumnName("at");
        b.Property(x => x.Note).HasColumnName("note").HasMaxLength(300);
        b.HasOne<Order>().WithMany().HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.OrderId, x.At });
    }
}
