using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSuppliers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "supplier_id",
                table: "stock_movements",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "suppliers",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    contact_name = table.Column<string>(type: "text", nullable: true),
                    phone = table.Column<string>(type: "text", nullable: true),
                    note = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    shop_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_suppliers", x => x.id);
                    table.UniqueConstraint("ak_suppliers_shop_id_id", x => new { x.shop_id, x.id });
                    table.ForeignKey(
                        name: "fk_suppliers_shops_shop_id",
                        column: x => x.shop_id,
                        principalTable: "shops",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_stock_movements_shop_id_supplier_id",
                table: "stock_movements",
                columns: new[] { "shop_id", "supplier_id" });

            migrationBuilder.AddCheckConstraint(
                name: "ck_stock_movements_supplier",
                table: "stock_movements",
                sql: "supplier_id is null or reason = 'purchase'");

            migrationBuilder.CreateIndex(
                name: "ix_suppliers_shop_id_name",
                table: "suppliers",
                columns: new[] { "shop_id", "name" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_movements_suppliers_shop_id_supplier_id",
                table: "stock_movements",
                columns: new[] { "shop_id", "supplier_id" },
                principalTable: "suppliers",
                principalColumns: new[] { "shop_id", "id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_stock_movements_suppliers_shop_id_supplier_id",
                table: "stock_movements");

            migrationBuilder.DropTable(
                name: "suppliers");

            migrationBuilder.DropIndex(
                name: "ix_stock_movements_shop_id_supplier_id",
                table: "stock_movements");

            migrationBuilder.DropCheckConstraint(
                name: "ck_stock_movements_supplier",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "supplier_id",
                table: "stock_movements");
        }
    }
}
