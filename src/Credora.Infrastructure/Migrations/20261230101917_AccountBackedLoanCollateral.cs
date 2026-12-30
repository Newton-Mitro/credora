using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AccountBackedLoanCollateral : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "DepositAccountId",
                table: "loan_application_collateral",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PledgedAmount",
                table: "loan_application_collateral",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PledgedCurrencyCode",
                table: "loan_application_collateral",
                type: "character varying(3)",
                maxLength: 3,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReleaseNotes",
                table: "loan_application_collateral",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ReleasedAt",
                table: "loan_application_collateral",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ReleasedByUserId",
                table: "loan_application_collateral",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ShareAccountId",
                table: "loan_application_collateral",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Source",
                table: "loan_application_collateral",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "Other");

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_collateral_DepositAccountId_OrganizationId",
                table: "loan_application_collateral",
                columns: new[] { "DepositAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_collateral_OrganizationId_DepositAccountId~",
                table: "loan_application_collateral",
                columns: new[] { "OrganizationId", "DepositAccountId", "ReleasedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_collateral_OrganizationId_ShareAccountId_R~",
                table: "loan_application_collateral",
                columns: new[] { "OrganizationId", "ShareAccountId", "ReleasedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_collateral_ShareAccountId_OrganizationId",
                table: "loan_application_collateral",
                columns: new[] { "ShareAccountId", "OrganizationId" });

            migrationBuilder.AddForeignKey(
                name: "FK_loan_application_collateral_deposit_accounts_DepositAccount~",
                table: "loan_application_collateral",
                columns: new[] { "DepositAccountId", "OrganizationId" },
                principalTable: "deposit_accounts",
                principalColumns: new[] { "Id", "OrganizationId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_loan_application_collateral_share_accounts_ShareAccountId_O~",
                table: "loan_application_collateral",
                columns: new[] { "ShareAccountId", "OrganizationId" },
                principalTable: "share_accounts",
                principalColumns: new[] { "Id", "OrganizationId" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_loan_application_collateral_deposit_accounts_DepositAccount~",
                table: "loan_application_collateral");

            migrationBuilder.DropForeignKey(
                name: "FK_loan_application_collateral_share_accounts_ShareAccountId_O~",
                table: "loan_application_collateral");

            migrationBuilder.DropIndex(
                name: "IX_loan_application_collateral_DepositAccountId_OrganizationId",
                table: "loan_application_collateral");

            migrationBuilder.DropIndex(
                name: "IX_loan_application_collateral_OrganizationId_DepositAccountId~",
                table: "loan_application_collateral");

            migrationBuilder.DropIndex(
                name: "IX_loan_application_collateral_OrganizationId_ShareAccountId_R~",
                table: "loan_application_collateral");

            migrationBuilder.DropIndex(
                name: "IX_loan_application_collateral_ShareAccountId_OrganizationId",
                table: "loan_application_collateral");

            migrationBuilder.DropColumn(
                name: "DepositAccountId",
                table: "loan_application_collateral");

            migrationBuilder.DropColumn(
                name: "PledgedAmount",
                table: "loan_application_collateral");

            migrationBuilder.DropColumn(
                name: "PledgedCurrencyCode",
                table: "loan_application_collateral");

            migrationBuilder.DropColumn(
                name: "ReleaseNotes",
                table: "loan_application_collateral");

            migrationBuilder.DropColumn(
                name: "ReleasedAt",
                table: "loan_application_collateral");

            migrationBuilder.DropColumn(
                name: "ReleasedByUserId",
                table: "loan_application_collateral");

            migrationBuilder.DropColumn(
                name: "ShareAccountId",
                table: "loan_application_collateral");

            migrationBuilder.DropColumn(
                name: "Source",
                table: "loan_application_collateral");
        }
    }
}
