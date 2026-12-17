using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class LoanRepaymentPosting : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BankTransferReference",
                table: "loan_application_repayment_entries",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Channel",
                table: "loan_application_repayment_entries",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "FundingAccountId",
                table: "loan_application_repayment_entries",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TellerSessionId",
                table: "loan_application_repayment_entries",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RepaymentEntryId",
                table: "loan_account_subledger_entries",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_loan_account_subledger_entries_OrganizationId_RepaymentEntr~",
                table: "loan_account_subledger_entries",
                columns: new[] { "OrganizationId", "RepaymentEntryId" },
                unique: true,
                filter: "\"RepaymentEntryId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_loan_account_subledger_entries_RepaymentEntryId_Organizatio~",
                table: "loan_account_subledger_entries",
                columns: new[] { "RepaymentEntryId", "OrganizationId" });

            migrationBuilder.AddForeignKey(
                name: "FK_loan_account_subledger_entries_loan_application_repayment_e~",
                table: "loan_account_subledger_entries",
                columns: new[] { "RepaymentEntryId", "OrganizationId" },
                principalTable: "loan_application_repayment_entries",
                principalColumns: new[] { "Id", "OrganizationId" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_loan_account_subledger_entries_loan_application_repayment_e~",
                table: "loan_account_subledger_entries");

            migrationBuilder.DropIndex(
                name: "IX_loan_account_subledger_entries_OrganizationId_RepaymentEntr~",
                table: "loan_account_subledger_entries");

            migrationBuilder.DropIndex(
                name: "IX_loan_account_subledger_entries_RepaymentEntryId_Organizatio~",
                table: "loan_account_subledger_entries");

            migrationBuilder.DropColumn(
                name: "BankTransferReference",
                table: "loan_application_repayment_entries");

            migrationBuilder.DropColumn(
                name: "Channel",
                table: "loan_application_repayment_entries");

            migrationBuilder.DropColumn(
                name: "FundingAccountId",
                table: "loan_application_repayment_entries");

            migrationBuilder.DropColumn(
                name: "TellerSessionId",
                table: "loan_application_repayment_entries");

            migrationBuilder.DropColumn(
                name: "RepaymentEntryId",
                table: "loan_account_subledger_entries");
        }
    }
}
