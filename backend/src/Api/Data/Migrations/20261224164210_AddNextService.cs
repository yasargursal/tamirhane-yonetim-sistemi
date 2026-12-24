using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddNextService : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "next_service_km",
                table: "vehicles",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "next_service_on",
                table: "vehicles",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "service_reminded_on",
                table: "vehicles",
                type: "date",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_vehicles_shop_id_next_service_on",
                table: "vehicles",
                columns: new[] { "shop_id", "next_service_on" });

            migrationBuilder.AddCheckConstraint(
                name: "ck_vehicles_next_service_km",
                table: "vehicles",
                sql: "next_service_km > 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_vehicles_next_service_on",
                table: "vehicles",
                sql: "next_service_on is not null or (next_service_km is null and service_reminded_on is null)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_vehicles_shop_id_next_service_on",
                table: "vehicles");

            migrationBuilder.DropCheckConstraint(
                name: "ck_vehicles_next_service_km",
                table: "vehicles");

            migrationBuilder.DropCheckConstraint(
                name: "ck_vehicles_next_service_on",
                table: "vehicles");

            migrationBuilder.DropColumn(
                name: "next_service_km",
                table: "vehicles");

            migrationBuilder.DropColumn(
                name: "next_service_on",
                table: "vehicles");

            migrationBuilder.DropColumn(
                name: "service_reminded_on",
                table: "vehicles");
        }
    }
}
