using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPurchasePrice : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "unit_cost",
                table: "work_order_items",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "unit_cost",
                table: "stock_movements",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "purchase_price",
                table: "parts",
                type: "numeric(12,2)",
                precision: 12,
                scale: 2,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_work_order_items_unit_cost",
                table: "work_order_items",
                sql: "unit_cost >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_stock_movements_unit_cost",
                table: "stock_movements",
                sql: "unit_cost >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_parts_purchase_price",
                table: "parts",
                sql: "purchase_price >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_work_order_items_unit_cost",
                table: "work_order_items");

            migrationBuilder.DropCheckConstraint(
                name: "ck_stock_movements_unit_cost",
                table: "stock_movements");

            migrationBuilder.DropCheckConstraint(
                name: "ck_parts_purchase_price",
                table: "parts");

            migrationBuilder.DropColumn(
                name: "unit_cost",
                table: "work_order_items");

            migrationBuilder.DropColumn(
                name: "unit_cost",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "purchase_price",
                table: "parts");
        }
    }
}
