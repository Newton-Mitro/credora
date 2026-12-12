using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPaymentOrganizationForeignKeys : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_payment_transactions_CustomerId_OrganizationId",
                table: "payment_transactions",
                columns: new[] { "CustomerId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_payment_transactions_DepositAccountId_OrganizationId",
                table: "payment_transactions",
                columns: new[] { "DepositAccountId", "OrganizationId" });

            migrationBuilder.AddForeignKey(
                name: "FK_payment_transactions_customers_CustomerId_OrganizationId",
                table: "payment_transactions",
                columns: new[] { "CustomerId", "OrganizationId" },
                principalTable: "customers",
                principalColumns: new[] { "Id", "OrganizationId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_payment_transactions_deposit_accounts_DepositAccountId_Orga~",
                table: "payment_transactions",
                columns: new[] { "DepositAccountId", "OrganizationId" },
                principalTable: "deposit_accounts",
                principalColumns: new[] { "Id", "OrganizationId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_payment_transactions_organizations_OrganizationId",
                table: "payment_transactions",
                column: "OrganizationId",
                principalTable: "organizations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_payment_transactions_customers_CustomerId_OrganizationId",
                table: "payment_transactions");

            migrationBuilder.DropForeignKey(
                name: "FK_payment_transactions_deposit_accounts_DepositAccountId_Orga~",
                table: "payment_transactions");

            migrationBuilder.DropForeignKey(
                name: "FK_payment_transactions_organizations_OrganizationId",
                table: "payment_transactions");

            migrationBuilder.DropIndex(
                name: "IX_payment_transactions_CustomerId_OrganizationId",
                table: "payment_transactions");

            migrationBuilder.DropIndex(
                name: "IX_payment_transactions_DepositAccountId_OrganizationId",
                table: "payment_transactions");
        }
    }
}
