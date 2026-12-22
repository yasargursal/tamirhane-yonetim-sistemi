using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "shops",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    phone = table.Column<string>(type: "text", nullable: true),
                    next_work_order_no = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_shops", x => x.id);
                    table.CheckConstraint("ck_shops_next_work_order_no", "next_work_order_no > 0");
                });

            migrationBuilder.CreateTable(
                name: "customers",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    full_name = table.Column<string>(type: "text", nullable: false),
                    phone = table.Column<string>(type: "text", nullable: true),
                    note = table.Column<string>(type: "text", nullable: true),
                    shop_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_customers", x => x.id);
                    table.UniqueConstraint("ak_customers_shop_id_id", x => new { x.shop_id, x.id });
                    table.ForeignKey(
                        name: "fk_customers_shops_shop_id",
                        column: x => x.shop_id,
                        principalTable: "shops",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "parts",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    code = table.Column<string>(type: "text", nullable: true),
                    unit = table.Column<string>(type: "text", nullable: false),
                    quantity_on_hand = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: false),
                    min_quantity = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: false),
                    sale_price = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    shop_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_parts", x => x.id);
                    table.UniqueConstraint("ak_parts_shop_id_id", x => new { x.shop_id, x.id });
                    table.CheckConstraint("ck_parts_min_quantity", "min_quantity >= 0");
                    table.CheckConstraint("ck_parts_quantity_on_hand", "quantity_on_hand >= 0");
                    table.CheckConstraint("ck_parts_sale_price", "sale_price >= 0");
                    table.ForeignKey(
                        name: "fk_parts_shops_shop_id",
                        column: x => x.shop_id,
                        principalTable: "shops",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    full_name = table.Column<string>(type: "text", nullable: false),
                    username = table.Column<string>(type: "text", nullable: false),
                    password_hash = table.Column<string>(type: "text", nullable: false),
                    role = table.Column<string>(type: "text", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    shop_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_users", x => x.id);
                    table.UniqueConstraint("ak_users_shop_id_id", x => new { x.shop_id, x.id });
                    table.CheckConstraint("ck_users_role", "role in ('owner', 'cashier', 'mechanic')");
                    table.ForeignKey(
                        name: "fk_users_shops_shop_id",
                        column: x => x.shop_id,
                        principalTable: "shops",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "vehicles",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    plate = table.Column<string>(type: "text", nullable: false),
                    brand = table.Column<string>(type: "text", nullable: true),
                    model = table.Column<string>(type: "text", nullable: true),
                    year = table.Column<int>(type: "integer", nullable: true),
                    shop_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_vehicles", x => x.id);
                    table.UniqueConstraint("ak_vehicles_shop_id_id", x => new { x.shop_id, x.id });
                    table.CheckConstraint("ck_vehicles_plate", "plate ~ '^[A-Z0-9]+$'");
                    table.ForeignKey(
                        name: "fk_vehicles_customers_shop_id_customer_id",
                        columns: x => new { x.shop_id, x.customer_id },
                        principalTable: "customers",
                        principalColumns: new[] { "shop_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_vehicles_shops_shop_id",
                        column: x => x.shop_id,
                        principalTable: "shops",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "work_orders",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    number = table.Column<int>(type: "integer", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    vehicle_id = table.Column<Guid>(type: "uuid", nullable: false),
                    assigned_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    status = table.Column<string>(type: "text", nullable: false),
                    complaint = table.Column<string>(type: "text", nullable: false),
                    odometer_km = table.Column<int>(type: "integer", nullable: true),
                    delivered_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    shop_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_work_orders", x => x.id);
                    table.UniqueConstraint("ak_work_orders_shop_id_id", x => new { x.shop_id, x.id });
                    table.CheckConstraint("ck_work_orders_odometer_km", "odometer_km >= 0");
                    table.CheckConstraint("ck_work_orders_status", "status in ('waiting', 'in_progress', 'ready', 'delivered', 'cancelled')");
                    table.ForeignKey(
                        name: "fk_work_orders_customers_shop_id_customer_id",
                        columns: x => new { x.shop_id, x.customer_id },
                        principalTable: "customers",
                        principalColumns: new[] { "shop_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_work_orders_shops_shop_id",
                        column: x => x.shop_id,
                        principalTable: "shops",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_work_orders_users_shop_id_assigned_user_id",
                        columns: x => new { x.shop_id, x.assigned_user_id },
                        principalTable: "users",
                        principalColumns: new[] { "shop_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_work_orders_vehicles_shop_id_vehicle_id",
                        columns: x => new { x.shop_id, x.vehicle_id },
                        principalTable: "vehicles",
                        principalColumns: new[] { "shop_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "account_transactions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                    work_order_id = table.Column<Guid>(type: "uuid", nullable: true),
                    type = table.Column<string>(type: "text", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    payment_method = table.Column<string>(type: "text", nullable: true),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    note = table.Column<string>(type: "text", nullable: true),
                    shop_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_account_transactions", x => x.id);
                    table.UniqueConstraint("ak_account_transactions_shop_id_id", x => new { x.shop_id, x.id });
                    table.CheckConstraint("ck_account_transactions_payment_method", "payment_method in ('cash', 'card', 'transfer')");
                    table.CheckConstraint("ck_account_transactions_type_amount", "(type = 'charge' and amount > 0) or (type = 'payment' and amount < 0) or (type = 'correction' and amount <> 0)");
                    table.ForeignKey(
                        name: "fk_account_transactions_customers_shop_id_customer_id",
                        columns: x => new { x.shop_id, x.customer_id },
                        principalTable: "customers",
                        principalColumns: new[] { "shop_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_account_transactions_shops_shop_id",
                        column: x => x.shop_id,
                        principalTable: "shops",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_account_transactions_users_shop_id_user_id",
                        columns: x => new { x.shop_id, x.user_id },
                        principalTable: "users",
                        principalColumns: new[] { "shop_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_account_transactions_work_orders_shop_id_work_order_id",
                        columns: x => new { x.shop_id, x.work_order_id },
                        principalTable: "work_orders",
                        principalColumns: new[] { "shop_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "work_order_items",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    work_order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(type: "text", nullable: false),
                    part_id = table.Column<Guid>(type: "uuid", nullable: true),
                    description = table.Column<string>(type: "text", nullable: false),
                    quantity = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: false),
                    unit_price = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    removed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    shop_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_work_order_items", x => x.id);
                    table.UniqueConstraint("ak_work_order_items_shop_id_id", x => new { x.shop_id, x.id });
                    table.CheckConstraint("ck_work_order_items_quantity", "quantity > 0");
                    table.CheckConstraint("ck_work_order_items_type_part_id", "(type = 'part' and part_id is not null) or (type = 'labor' and part_id is null)");
                    table.CheckConstraint("ck_work_order_items_unit_price", "unit_price >= 0");
                    table.ForeignKey(
                        name: "fk_work_order_items_parts_shop_id_part_id",
                        columns: x => new { x.shop_id, x.part_id },
                        principalTable: "parts",
                        principalColumns: new[] { "shop_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_work_order_items_shops_shop_id",
                        column: x => x.shop_id,
                        principalTable: "shops",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_work_order_items_work_orders_shop_id_work_order_id",
                        columns: x => new { x.shop_id, x.work_order_id },
                        principalTable: "work_orders",
                        principalColumns: new[] { "shop_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "stock_movements",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    part_id = table.Column<Guid>(type: "uuid", nullable: false),
                    quantity_change = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: false),
                    reason = table.Column<string>(type: "text", nullable: false),
                    work_order_item_id = table.Column<Guid>(type: "uuid", nullable: true),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    note = table.Column<string>(type: "text", nullable: true),
                    shop_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_stock_movements", x => x.id);
                    table.UniqueConstraint("ak_stock_movements_shop_id_id", x => new { x.shop_id, x.id });
                    table.CheckConstraint("ck_stock_movements_quantity_change", "quantity_change <> 0");
                    table.CheckConstraint("ck_stock_movements_reason", "reason in ('purchase', 'work_order', 'return', 'correction')");
                    table.ForeignKey(
                        name: "fk_stock_movements_parts_shop_id_part_id",
                        columns: x => new { x.shop_id, x.part_id },
                        principalTable: "parts",
                        principalColumns: new[] { "shop_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_stock_movements_shops_shop_id",
                        column: x => x.shop_id,
                        principalTable: "shops",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_stock_movements_users_shop_id_user_id",
                        columns: x => new { x.shop_id, x.user_id },
                        principalTable: "users",
                        principalColumns: new[] { "shop_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_stock_movements_work_order_items_shop_id_work_order_item_id",
                        columns: x => new { x.shop_id, x.work_order_item_id },
                        principalTable: "work_order_items",
                        principalColumns: new[] { "shop_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_account_transactions_shop_id_customer_id",
                table: "account_transactions",
                columns: new[] { "shop_id", "customer_id" });

            migrationBuilder.CreateIndex(
                name: "ix_account_transactions_shop_id_user_id",
                table: "account_transactions",
                columns: new[] { "shop_id", "user_id" });

            migrationBuilder.CreateIndex(
                name: "ix_account_transactions_shop_id_work_order_id",
                table: "account_transactions",
                columns: new[] { "shop_id", "work_order_id" });

            migrationBuilder.CreateIndex(
                name: "ix_account_transactions_work_order_id",
                table: "account_transactions",
                column: "work_order_id",
                unique: true,
                filter: "type = 'charge'");

            migrationBuilder.CreateIndex(
                name: "ix_stock_movements_shop_id_part_id",
                table: "stock_movements",
                columns: new[] { "shop_id", "part_id" });

            migrationBuilder.CreateIndex(
                name: "ix_stock_movements_shop_id_user_id",
                table: "stock_movements",
                columns: new[] { "shop_id", "user_id" });

            migrationBuilder.CreateIndex(
                name: "ix_stock_movements_shop_id_work_order_item_id",
                table: "stock_movements",
                columns: new[] { "shop_id", "work_order_item_id" });

            migrationBuilder.CreateIndex(
                name: "ix_users_username",
                table: "users",
                column: "username",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_vehicles_shop_id_customer_id",
                table: "vehicles",
                columns: new[] { "shop_id", "customer_id" });

            migrationBuilder.CreateIndex(
                name: "ix_vehicles_shop_id_plate",
                table: "vehicles",
                columns: new[] { "shop_id", "plate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_work_order_items_shop_id_part_id",
                table: "work_order_items",
                columns: new[] { "shop_id", "part_id" });

            migrationBuilder.CreateIndex(
                name: "ix_work_order_items_shop_id_work_order_id",
                table: "work_order_items",
                columns: new[] { "shop_id", "work_order_id" });

            migrationBuilder.CreateIndex(
                name: "ix_work_orders_shop_id_assigned_user_id",
                table: "work_orders",
                columns: new[] { "shop_id", "assigned_user_id" });

            migrationBuilder.CreateIndex(
                name: "ix_work_orders_shop_id_customer_id",
                table: "work_orders",
                columns: new[] { "shop_id", "customer_id" });

            migrationBuilder.CreateIndex(
                name: "ix_work_orders_shop_id_number",
                table: "work_orders",
                columns: new[] { "shop_id", "number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_work_orders_shop_id_status",
                table: "work_orders",
                columns: new[] { "shop_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_work_orders_shop_id_vehicle_id",
                table: "work_orders",
                columns: new[] { "shop_id", "vehicle_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "account_transactions");

            migrationBuilder.DropTable(
                name: "stock_movements");

            migrationBuilder.DropTable(
                name: "work_order_items");

            migrationBuilder.DropTable(
                name: "parts");

            migrationBuilder.DropTable(
                name: "work_orders");

            migrationBuilder.DropTable(
                name: "users");

            migrationBuilder.DropTable(
                name: "vehicles");

            migrationBuilder.DropTable(
                name: "customers");

            migrationBuilder.DropTable(
                name: "shops");
        }
    }
}
