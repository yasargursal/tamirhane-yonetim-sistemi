using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPurchaseOrders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "next_purchase_order_no",
                table: "shops",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateTable(
                name: "purchase_orders",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    number = table.Column<int>(type: "integer", nullable: false),
                    supplier_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    note = table.Column<string>(type: "text", nullable: true),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    idempotency_key = table.Column<Guid>(type: "uuid", nullable: true),
                    shop_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_purchase_orders", x => x.id);
                    table.UniqueConstraint("ak_purchase_orders_shop_id_id", x => new { x.shop_id, x.id });
                    table.CheckConstraint("ck_purchase_orders_status", "status in ('open', 'received', 'cancelled')");
                    table.ForeignKey(
                        name: "fk_purchase_orders_shops_shop_id",
                        column: x => x.shop_id,
                        principalTable: "shops",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_purchase_orders_suppliers_shop_id_supplier_id",
                        columns: x => new { x.shop_id, x.supplier_id },
                        principalTable: "suppliers",
                        principalColumns: new[] { "shop_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_purchase_orders_users_shop_id_user_id",
                        columns: x => new { x.shop_id, x.user_id },
                        principalTable: "users",
                        principalColumns: new[] { "shop_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "purchase_order_items",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    purchase_order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    part_id = table.Column<Guid>(type: "uuid", nullable: false),
                    quantity = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: false),
                    stock_movement_id = table.Column<Guid>(type: "uuid", nullable: true),
                    shop_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_purchase_order_items", x => x.id);
                    table.UniqueConstraint("ak_purchase_order_items_shop_id_id", x => new { x.shop_id, x.id });
                    table.CheckConstraint("ck_purchase_order_items_quantity", "quantity > 0");
                    table.ForeignKey(
                        name: "fk_purchase_order_items_parts_shop_id_part_id",
                        columns: x => new { x.shop_id, x.part_id },
                        principalTable: "parts",
                        principalColumns: new[] { "shop_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_purchase_order_items_purchase_orders_shop_id_purchase_order",
                        columns: x => new { x.shop_id, x.purchase_order_id },
                        principalTable: "purchase_orders",
                        principalColumns: new[] { "shop_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_purchase_order_items_shops_shop_id",
                        column: x => x.shop_id,
                        principalTable: "shops",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_purchase_order_items_stock_movements_shop_id_stock_movement",
                        columns: x => new { x.shop_id, x.stock_movement_id },
                        principalTable: "stock_movements",
                        principalColumns: new[] { "shop_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_shops_next_purchase_order_no",
                table: "shops",
                sql: "next_purchase_order_no > 0");

            migrationBuilder.CreateIndex(
                name: "ix_purchase_order_items_shop_id_part_id",
                table: "purchase_order_items",
                columns: new[] { "shop_id", "part_id" });

            migrationBuilder.CreateIndex(
                name: "ix_purchase_order_items_shop_id_purchase_order_id_part_id",
                table: "purchase_order_items",
                columns: new[] { "shop_id", "purchase_order_id", "part_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_purchase_order_items_shop_id_stock_movement_id",
                table: "purchase_order_items",
                columns: new[] { "shop_id", "stock_movement_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_purchase_orders_shop_id_idempotency_key",
                table: "purchase_orders",
                columns: new[] { "shop_id", "idempotency_key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_purchase_orders_shop_id_number",
                table: "purchase_orders",
                columns: new[] { "shop_id", "number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_purchase_orders_shop_id_status",
                table: "purchase_orders",
                columns: new[] { "shop_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_purchase_orders_shop_id_supplier_id",
                table: "purchase_orders",
                columns: new[] { "shop_id", "supplier_id" });

            migrationBuilder.CreateIndex(
                name: "ix_purchase_orders_shop_id_user_id",
                table: "purchase_orders",
                columns: new[] { "shop_id", "user_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "purchase_order_items");

            migrationBuilder.DropTable(
                name: "purchase_orders");

            migrationBuilder.DropCheckConstraint(
                name: "ck_shops_next_purchase_order_no",
                table: "shops");

            migrationBuilder.DropColumn(
                name: "next_purchase_order_no",
                table: "shops");
        }
    }
}
