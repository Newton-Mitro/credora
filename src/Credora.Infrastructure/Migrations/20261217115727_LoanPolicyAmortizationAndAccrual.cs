using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class LoanPolicyAmortizationAndAccrual : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "InterestIncomeAccountId",
                table: "loan_products",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ProcessingFeeIncomeAccountId",
                table: "loan_products",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "GracePeriodDays",
                table: "loan_application_repayment_schedules",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "InterestCalculationMethod",
                table: "loan_application_repayment_schedules",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "PolicyGenerated",
                table: "loan_application_repayment_schedules",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "RepaymentFrequency",
                table: "loan_application_repayment_schedules",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TermMonths",
                table: "loan_application_repayment_schedules",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "TotalInterest",
                table: "loan_application_repayment_schedules",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "InterestAmount",
                table: "loan_application_repayment_installments",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<Guid>(
                name: "InterestIncomeAccountId",
                table: "loan_accounts",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "LoanReceivableAccountId",
                table: "loan_accounts",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ProcessingFeeIncomeAccountId",
                table: "loan_accounts",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RepaymentInstallmentId",
                table: "loan_account_subledger_entries",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_loan_products_InterestIncomeAccountId_OrganizationId",
                table: "loan_products",
                columns: new[] { "InterestIncomeAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_products_ProcessingFeeIncomeAccountId_OrganizationId",
                table: "loan_products",
                columns: new[] { "ProcessingFeeIncomeAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_accounts_InterestIncomeAccountId_OrganizationId",
                table: "loan_accounts",
                columns: new[] { "InterestIncomeAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_accounts_LoanReceivableAccountId_OrganizationId",
                table: "loan_accounts",
                columns: new[] { "LoanReceivableAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_accounts_ProcessingFeeIncomeAccountId_OrganizationId",
                table: "loan_accounts",
                columns: new[] { "ProcessingFeeIncomeAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_account_subledger_entries_OrganizationId_RepaymentInst~",
                table: "loan_account_subledger_entries",
                columns: new[] { "OrganizationId", "RepaymentInstallmentId" },
                unique: true,
                filter: "\"RepaymentInstallmentId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_loan_account_subledger_entries_RepaymentInstallmentId_Organ~",
                table: "loan_account_subledger_entries",
                columns: new[] { "RepaymentInstallmentId", "OrganizationId" });

            migrationBuilder.AddForeignKey(
                name: "FK_loan_account_subledger_entries_loan_application_repayment_i~",
                table: "loan_account_subledger_entries",
                columns: new[] { "RepaymentInstallmentId", "OrganizationId" },
                principalTable: "loan_application_repayment_installments",
                principalColumns: new[] { "Id", "OrganizationId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_loan_accounts_chart_of_accounts_InterestIncomeAccountId_Org~",
                table: "loan_accounts",
                columns: new[] { "InterestIncomeAccountId", "OrganizationId" },
                principalTable: "chart_of_accounts",
                principalColumns: new[] { "Id", "OrganizationId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_loan_accounts_chart_of_accounts_LoanReceivableAccountId_Org~",
                table: "loan_accounts",
                columns: new[] { "LoanReceivableAccountId", "OrganizationId" },
                principalTable: "chart_of_accounts",
                principalColumns: new[] { "Id", "OrganizationId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_loan_accounts_chart_of_accounts_ProcessingFeeIncomeAccountI~",
                table: "loan_accounts",
                columns: new[] { "ProcessingFeeIncomeAccountId", "OrganizationId" },
                principalTable: "chart_of_accounts",
                principalColumns: new[] { "Id", "OrganizationId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_loan_products_chart_of_accounts_InterestIncomeAccountId_Org~",
                table: "loan_products",
                columns: new[] { "InterestIncomeAccountId", "OrganizationId" },
                principalTable: "chart_of_accounts",
                principalColumns: new[] { "Id", "OrganizationId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_loan_products_chart_of_accounts_ProcessingFeeIncomeAccountI~",
                table: "loan_products",
                columns: new[] { "ProcessingFeeIncomeAccountId", "OrganizationId" },
                principalTable: "chart_of_accounts",
                principalColumns: new[] { "Id", "OrganizationId" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_loan_account_subledger_entries_loan_application_repayment_i~",
                table: "loan_account_subledger_entries");

            migrationBuilder.DropForeignKey(
                name: "FK_loan_accounts_chart_of_accounts_InterestIncomeAccountId_Org~",
                table: "loan_accounts");

            migrationBuilder.DropForeignKey(
                name: "FK_loan_accounts_chart_of_accounts_LoanReceivableAccountId_Org~",
                table: "loan_accounts");

            migrationBuilder.DropForeignKey(
                name: "FK_loan_accounts_chart_of_accounts_ProcessingFeeIncomeAccountI~",
                table: "loan_accounts");

            migrationBuilder.DropForeignKey(
                name: "FK_loan_products_chart_of_accounts_InterestIncomeAccountId_Org~",
                table: "loan_products");

            migrationBuilder.DropForeignKey(
                name: "FK_loan_products_chart_of_accounts_ProcessingFeeIncomeAccountI~",
                table: "loan_products");

            migrationBuilder.DropIndex(
                name: "IX_loan_products_InterestIncomeAccountId_OrganizationId",
                table: "loan_products");

            migrationBuilder.DropIndex(
                name: "IX_loan_products_ProcessingFeeIncomeAccountId_OrganizationId",
                table: "loan_products");

            migrationBuilder.DropIndex(
                name: "IX_loan_accounts_InterestIncomeAccountId_OrganizationId",
                table: "loan_accounts");

            migrationBuilder.DropIndex(
                name: "IX_loan_accounts_LoanReceivableAccountId_OrganizationId",
                table: "loan_accounts");

            migrationBuilder.DropIndex(
                name: "IX_loan_accounts_ProcessingFeeIncomeAccountId_OrganizationId",
                table: "loan_accounts");

            migrationBuilder.DropIndex(
                name: "IX_loan_account_subledger_entries_OrganizationId_RepaymentInst~",
                table: "loan_account_subledger_entries");

            migrationBuilder.DropIndex(
                name: "IX_loan_account_subledger_entries_RepaymentInstallmentId_Organ~",
                table: "loan_account_subledger_entries");

            migrationBuilder.DropColumn(
                name: "InterestIncomeAccountId",
                table: "loan_products");

            migrationBuilder.DropColumn(
                name: "ProcessingFeeIncomeAccountId",
                table: "loan_products");

            migrationBuilder.DropColumn(
                name: "GracePeriodDays",
                table: "loan_application_repayment_schedules");

            migrationBuilder.DropColumn(
                name: "InterestCalculationMethod",
                table: "loan_application_repayment_schedules");

            migrationBuilder.DropColumn(
                name: "PolicyGenerated",
                table: "loan_application_repayment_schedules");

            migrationBuilder.DropColumn(
                name: "RepaymentFrequency",
                table: "loan_application_repayment_schedules");

            migrationBuilder.DropColumn(
                name: "TermMonths",
                table: "loan_application_repayment_schedules");

            migrationBuilder.DropColumn(
                name: "TotalInterest",
                table: "loan_application_repayment_schedules");

            migrationBuilder.DropColumn(
                name: "InterestAmount",
                table: "loan_application_repayment_installments");

            migrationBuilder.DropColumn(
                name: "InterestIncomeAccountId",
                table: "loan_accounts");

            migrationBuilder.DropColumn(
                name: "LoanReceivableAccountId",
                table: "loan_accounts");

            migrationBuilder.DropColumn(
                name: "ProcessingFeeIncomeAccountId",
                table: "loan_accounts");

            migrationBuilder.DropColumn(
                name: "RepaymentInstallmentId",
                table: "loan_account_subledger_entries");
        }
    }
}
