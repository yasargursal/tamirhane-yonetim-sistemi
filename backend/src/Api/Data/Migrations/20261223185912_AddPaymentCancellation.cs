using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPaymentCancellation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_account_transactions_type_amount",
                table: "account_transactions");

            migrationBuilder.AddColumn<Guid>(
                name: "cancels_transaction_id",
                table: "account_transactions",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_account_transactions_shop_id_cancels_transaction_id",
                table: "account_transactions",
                columns: new[] { "shop_id", "cancels_transaction_id" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_account_transactions_cancels",
                table: "account_transactions",
                sql: "(type = 'cancellation') = (cancels_transaction_id is not null)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_account_transactions_type_amount",
                table: "account_transactions",
                sql: "(type = 'charge' and amount > 0) or (type = 'payment' and amount < 0) or (type = 'correction' and amount <> 0) or (type = 'cancellation' and amount > 0)");

            migrationBuilder.AddForeignKey(
                name: "fk_account_transactions_account_transactions_shop_id_cancels_t",
                table: "account_transactions",
                columns: new[] { "shop_id", "cancels_transaction_id" },
                principalTable: "account_transactions",
                principalColumns: new[] { "shop_id", "id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_account_transactions_account_transactions_shop_id_cancels_t",
                table: "account_transactions");

            migrationBuilder.DropIndex(
                name: "ix_account_transactions_shop_id_cancels_transaction_id",
                table: "account_transactions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_account_transactions_cancels",
                table: "account_transactions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_account_transactions_type_amount",
                table: "account_transactions");

            migrationBuilder.DropColumn(
                name: "cancels_transaction_id",
                table: "account_transactions");

            migrationBuilder.AddCheckConstraint(
                name: "ck_account_transactions_type_amount",
                table: "account_transactions",
                sql: "(type = 'charge' and amount > 0) or (type = 'payment' and amount < 0) or (type = 'correction' and amount <> 0)");
        }
    }
}
