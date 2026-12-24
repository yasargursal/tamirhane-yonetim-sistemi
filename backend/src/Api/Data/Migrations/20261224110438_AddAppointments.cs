using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAppointments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "appointments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    vehicle_id = table.Column<Guid>(type: "uuid", nullable: false),
                    scheduled_on = table.Column<DateOnly>(type: "date", nullable: false),
                    scheduled_time = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    complaint = table.Column<string>(type: "text", nullable: false),
                    cancel_reason = table.Column<string>(type: "text", nullable: true),
                    work_order_id = table.Column<Guid>(type: "uuid", nullable: true),
                    shop_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_appointments", x => x.id);
                    table.UniqueConstraint("ak_appointments_shop_id_id", x => new { x.shop_id, x.id });
                    table.CheckConstraint("ck_appointments_status", "status in ('expected', 'arrived', 'cancelled')");
                    table.CheckConstraint("ck_appointments_work_order", "(status = 'arrived') = (work_order_id is not null)");
                    table.ForeignKey(
                        name: "fk_appointments_shops_shop_id",
                        column: x => x.shop_id,
                        principalTable: "shops",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_appointments_vehicles_shop_id_vehicle_id",
                        columns: x => new { x.shop_id, x.vehicle_id },
                        principalTable: "vehicles",
                        principalColumns: new[] { "shop_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_appointments_work_orders_shop_id_work_order_id",
                        columns: x => new { x.shop_id, x.work_order_id },
                        principalTable: "work_orders",
                        principalColumns: new[] { "shop_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_appointments_shop_id_scheduled_on",
                table: "appointments",
                columns: new[] { "shop_id", "scheduled_on" });

            migrationBuilder.CreateIndex(
                name: "ix_appointments_shop_id_vehicle_id_scheduled_on",
                table: "appointments",
                columns: new[] { "shop_id", "vehicle_id", "scheduled_on" },
                unique: true,
                filter: "status <> 'cancelled'");

            migrationBuilder.CreateIndex(
                name: "ix_appointments_shop_id_work_order_id",
                table: "appointments",
                columns: new[] { "shop_id", "work_order_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "appointments");
        }
    }
}
