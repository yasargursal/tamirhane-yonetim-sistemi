using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSupplierTransactions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_stock_movements_reason",
                table: "stock_movements");

            migrationBuilder.AddColumn<Guid>(
                name: "cancels_movement_id",
                table: "stock_movements",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "supplier_transactions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    supplier_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(type: "text", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    payment_method = table.Column<string>(type: "text", nullable: true),
                    stock_movement_id = table.Column<Guid>(type: "uuid", nullable: true),
                    cancels_transaction_id = table.Column<Guid>(type: "uuid", nullable: true),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    note = table.Column<string>(type: "text", nullable: true),
                    idempotency_key = table.Column<Guid>(type: "uuid", nullable: true),
                    shop_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_supplier_transactions", x => x.id);
                    table.UniqueConstraint("ak_supplier_transactions_shop_id_id", x => new { x.shop_id, x.id });
                    table.CheckConstraint("ck_supplier_transactions_cancels", "(type = 'cancellation') = (cancels_transaction_id is not null)");
                    table.CheckConstraint("ck_supplier_transactions_payment_method", "payment_method in ('cash', 'card', 'transfer')");
                    table.CheckConstraint("ck_supplier_transactions_type_amount", "(type = 'purchase' and amount > 0 and stock_movement_id is not null) or (type = 'payment' and amount < 0) or (type in ('correction', 'cancellation') and amount <> 0)");
                    table.ForeignKey(
                        name: "fk_supplier_transactions_shops_shop_id",
                        column: x => x.shop_id,
                        principalTable: "shops",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_supplier_transactions_stock_movements_shop_id_stock_movemen",
                        columns: x => new { x.shop_id, x.stock_movement_id },
                        principalTable: "stock_movements",
                        principalColumns: new[] { "shop_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_supplier_transactions_supplier_transactions_shop_id_cancels",
                        columns: x => new { x.shop_id, x.cancels_transaction_id },
                        principalTable: "supplier_transactions",
                        principalColumns: new[] { "shop_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_supplier_transactions_suppliers_shop_id_supplier_id",
                        columns: x => new { x.shop_id, x.supplier_id },
                        principalTable: "suppliers",
                        principalColumns: new[] { "shop_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_supplier_transactions_users_shop_id_user_id",
                        columns: x => new { x.shop_id, x.user_id },
                        principalTable: "users",
                        principalColumns: new[] { "shop_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_stock_movements_shop_id_cancels_movement_id",
                table: "stock_movements",
                columns: new[] { "shop_id", "cancels_movement_id" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_stock_movements_cancels",
                table: "stock_movements",
                sql: "(reason = 'purchase_cancellation') = (cancels_movement_id is not null)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_stock_movements_reason",
                table: "stock_movements",
                sql: "reason in ('purchase', 'work_order', 'return', 'correction', 'purchase_cancellation')");

            migrationBuilder.CreateIndex(
                name: "ix_supplier_transactions_shop_id_cancels_transaction_id",
                table: "supplier_transactions",
                columns: new[] { "shop_id", "cancels_transaction_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_supplier_transactions_shop_id_idempotency_key",
                table: "supplier_transactions",
                columns: new[] { "shop_id", "idempotency_key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_supplier_transactions_shop_id_stock_movement_id",
                table: "supplier_transactions",
                columns: new[] { "shop_id", "stock_movement_id" });

            migrationBuilder.CreateIndex(
                name: "ix_supplier_transactions_shop_id_supplier_id",
                table: "supplier_transactions",
                columns: new[] { "shop_id", "supplier_id" });

            migrationBuilder.CreateIndex(
                name: "ix_supplier_transactions_shop_id_user_id",
                table: "supplier_transactions",
                columns: new[] { "shop_id", "user_id" });

            migrationBuilder.CreateIndex(
                name: "ix_supplier_transactions_stock_movement_id",
                table: "supplier_transactions",
                column: "stock_movement_id",
                unique: true,
                filter: "type = 'purchase'");

            migrationBuilder.AddForeignKey(
                name: "fk_stock_movements_stock_movements_shop_id_cancels_movement_id",
                table: "stock_movements",
                columns: new[] { "shop_id", "cancels_movement_id" },
                principalTable: "stock_movements",
                principalColumns: new[] { "shop_id", "id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_stock_movements_stock_movements_shop_id_cancels_movement_id",
                table: "stock_movements");

            migrationBuilder.DropTable(
                name: "supplier_transactions");

            migrationBuilder.DropIndex(
                name: "ix_stock_movements_shop_id_cancels_movement_id",
                table: "stock_movements");

            migrationBuilder.DropCheckConstraint(
                name: "ck_stock_movements_cancels",
                table: "stock_movements");

            migrationBuilder.DropCheckConstraint(
                name: "ck_stock_movements_reason",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "cancels_movement_id",
                table: "stock_movements");

            migrationBuilder.AddCheckConstraint(
                name: "ck_stock_movements_reason",
                table: "stock_movements",
                sql: "reason in ('purchase', 'work_order', 'return', 'correction')");
        }
    }
}
