using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddDiagnosisAndStatusHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "diagnosis",
                table: "work_orders",
                type: "text",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "work_order_status_changes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    work_order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    old_status = table.Column<string>(type: "text", nullable: true),
                    new_status = table.Column<string>(type: "text", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    shop_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_work_order_status_changes", x => x.id);
                    table.UniqueConstraint("ak_work_order_status_changes_shop_id_id", x => new { x.shop_id, x.id });
                    table.CheckConstraint("ck_work_order_status_changes_new_status", "new_status in ('waiting', 'in_progress', 'ready', 'delivered', 'cancelled')");
                    table.CheckConstraint("ck_work_order_status_changes_old_status", "old_status in ('waiting', 'in_progress', 'ready', 'delivered', 'cancelled')");
                    table.ForeignKey(
                        name: "fk_work_order_status_changes_shops_shop_id",
                        column: x => x.shop_id,
                        principalTable: "shops",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_work_order_status_changes_users_shop_id_user_id",
                        columns: x => new { x.shop_id, x.user_id },
                        principalTable: "users",
                        principalColumns: new[] { "shop_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_work_order_status_changes_work_orders_shop_id_work_order_id",
                        columns: x => new { x.shop_id, x.work_order_id },
                        principalTable: "work_orders",
                        principalColumns: new[] { "shop_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_work_order_status_changes_shop_id_user_id",
                table: "work_order_status_changes",
                columns: new[] { "shop_id", "user_id" });

            migrationBuilder.CreateIndex(
                name: "ix_work_order_status_changes_shop_id_work_order_id",
                table: "work_order_status_changes",
                columns: new[] { "shop_id", "work_order_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "work_order_status_changes");

            migrationBuilder.DropColumn(
                name: "diagnosis",
                table: "work_orders");
        }
    }
}
