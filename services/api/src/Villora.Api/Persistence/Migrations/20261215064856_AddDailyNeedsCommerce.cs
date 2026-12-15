using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Villora.Api.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDailyNeedsCommerce : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "commerce");

            migrationBuilder.CreateTable(
                name: "delivery_agents",
                schema: "commerce",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    display_name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    subdistrict_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_delivery_agents", x => x.id);
                    table.CheckConstraint("ck_delivery_agents_status", "status IN ('active', 'suspended')");
                });

            migrationBuilder.CreateTable(
                name: "sellers",
                schema: "commerce",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    shop_name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    village_id = table.Column<Guid>(type: "uuid", nullable: false),
                    subdistrict_id = table.Column<Guid>(type: "uuid", nullable: false),
                    commission_basis_points = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sellers", x => x.id);
                    table.CheckConstraint("ck_sellers_commission", "commission_basis_points BETWEEN 0 AND 5000");
                    table.CheckConstraint("ck_sellers_status", "status IN ('active', 'suspended')");
                });

            migrationBuilder.CreateTable(
                name: "orders",
                schema: "commerce",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    seller_id = table.Column<Guid>(type: "uuid", nullable: false),
                    village_id = table.Column<Guid>(type: "uuid", nullable: false),
                    subdistrict_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    subtotal_paise = table.Column<long>(type: "bigint", nullable: false),
                    commission_basis_points = table.Column<int>(type: "integer", nullable: false),
                    commission_paise = table.Column<long>(type: "bigint", nullable: true),
                    delivery_agent_id = table.Column<Guid>(type: "uuid", nullable: true),
                    delivery_address = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    contact_phone = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    note = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    reject_reason = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    payment_method = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: true),
                    collected_paise = table.Column<long>(type: "bigint", nullable: true),
                    idempotency_key = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    placed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    delivered_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_orders", x => x.id);
                    table.CheckConstraint("ck_orders_delivered_paid", "status <> 'delivered' OR (payment_method IS NOT NULL AND collected_paise IS NOT NULL AND commission_paise IS NOT NULL AND delivery_agent_id IS NOT NULL)");
                    table.CheckConstraint("ck_orders_payment_method", "payment_method IS NULL OR payment_method IN ('cash', 'upi')");
                    table.CheckConstraint("ck_orders_status", "status IN ('placed', 'accepted', 'rejected', 'cancelled', 'out_for_delivery', 'delivered')");
                    table.ForeignKey(
                        name: "FK_orders_delivery_agents_delivery_agent_id",
                        column: x => x.delivery_agent_id,
                        principalSchema: "commerce",
                        principalTable: "delivery_agents",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_orders_sellers_seller_id",
                        column: x => x.seller_id,
                        principalSchema: "commerce",
                        principalTable: "sellers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "products",
                schema: "commerce",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    seller_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    unit = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    category = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    price_paise = table.Column<long>(type: "bigint", nullable: false),
                    available = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_products", x => x.id);
                    table.CheckConstraint("ck_products_price", "price_paise > 0 AND price_paise <= 10000000");
                    table.ForeignKey(
                        name: "FK_products_sellers_seller_id",
                        column: x => x.seller_id,
                        principalSchema: "commerce",
                        principalTable: "sellers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "order_events",
                schema: "commerce",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    actor_role = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    actor_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    note = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_order_events", x => x.id);
                    table.ForeignKey(
                        name: "FK_order_events_orders_order_id",
                        column: x => x.order_id,
                        principalSchema: "commerce",
                        principalTable: "orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "order_items",
                schema: "commerce",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    unit = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    unit_price_paise = table.Column<long>(type: "bigint", nullable: false),
                    quantity = table.Column<int>(type: "integer", nullable: false),
                    line_total_paise = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_order_items", x => x.id);
                    table.CheckConstraint("ck_order_items_quantity", "quantity BETWEEN 1 AND 99");
                    table.ForeignKey(
                        name: "FK_order_items_orders_order_id",
                        column: x => x.order_id,
                        principalSchema: "commerce",
                        principalTable: "orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_order_items_products_product_id",
                        column: x => x.product_id,
                        principalSchema: "commerce",
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_delivery_agents_user_id",
                schema: "commerce",
                table: "delivery_agents",
                column: "user_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_order_events_order_id_at",
                schema: "commerce",
                table: "order_events",
                columns: new[] { "order_id", "at" });

            migrationBuilder.CreateIndex(
                name: "IX_order_items_order_id",
                schema: "commerce",
                table: "order_items",
                column: "order_id");

            migrationBuilder.CreateIndex(
                name: "IX_order_items_product_id",
                schema: "commerce",
                table: "order_items",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "IX_orders_customer_user_id_idempotency_key",
                schema: "commerce",
                table: "orders",
                columns: new[] { "customer_user_id", "idempotency_key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_orders_delivery_agent_id_status",
                schema: "commerce",
                table: "orders",
                columns: new[] { "delivery_agent_id", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_orders_seller_id_status_placed_at",
                schema: "commerce",
                table: "orders",
                columns: new[] { "seller_id", "status", "placed_at" });

            migrationBuilder.CreateIndex(
                name: "IX_orders_subdistrict_id_status_placed_at",
                schema: "commerce",
                table: "orders",
                columns: new[] { "subdistrict_id", "status", "placed_at" });

            migrationBuilder.CreateIndex(
                name: "IX_products_seller_id_name",
                schema: "commerce",
                table: "products",
                columns: new[] { "seller_id", "name" });

            migrationBuilder.CreateIndex(
                name: "IX_sellers_subdistrict_id_status",
                schema: "commerce",
                table: "sellers",
                columns: new[] { "subdistrict_id", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_sellers_user_id",
                schema: "commerce",
                table: "sellers",
                column: "user_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "order_events",
                schema: "commerce");

            migrationBuilder.DropTable(
                name: "order_items",
                schema: "commerce");

            migrationBuilder.DropTable(
                name: "orders",
                schema: "commerce");

            migrationBuilder.DropTable(
                name: "products",
                schema: "commerce");

            migrationBuilder.DropTable(
                name: "delivery_agents",
                schema: "commerce");

            migrationBuilder.DropTable(
                name: "sellers",
                schema: "commerce");
        }
    }
}
