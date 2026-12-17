using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class LoanOverdueLateFee : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                INSERT INTO "organization_role_permissions" ("OrganizationId", "RoleId", "PermissionCode")
                SELECT role."OrganizationId", role."Id", 'loan-applications.assess-late-fee'
                FROM "organization_roles" AS role
                WHERE role."Code" = 'LOAN_OFFICER'
                ON CONFLICT ("OrganizationId", "RoleId", "PermissionCode") DO NOTHING;
                """);
            migrationBuilder.AddColumn<Guid>(
                name: "LateFeeIncomeAccountId",
                table: "loan_products",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "LateFeePercent",
                table: "loan_application_repayment_schedules",
                type: "numeric(7,4)",
                precision: 7,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "LateFeeAmount",
                table: "loan_application_repayment_installments",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<Guid>(
                name: "LateFeeIncomeAccountId",
                table: "loan_accounts",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_loan_products_LateFeeIncomeAccountId_OrganizationId",
                table: "loan_products",
                columns: new[] { "LateFeeIncomeAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_accounts_LateFeeIncomeAccountId_OrganizationId",
                table: "loan_accounts",
                columns: new[] { "LateFeeIncomeAccountId", "OrganizationId" });

            migrationBuilder.AddForeignKey(
                name: "FK_loan_accounts_chart_of_accounts_LateFeeIncomeAccountId_Orga~",
                table: "loan_accounts",
                columns: new[] { "LateFeeIncomeAccountId", "OrganizationId" },
                principalTable: "chart_of_accounts",
                principalColumns: new[] { "Id", "OrganizationId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_loan_products_chart_of_accounts_LateFeeIncomeAccountId_Orga~",
                table: "loan_products",
                columns: new[] { "LateFeeIncomeAccountId", "OrganizationId" },
                principalTable: "chart_of_accounts",
                principalColumns: new[] { "Id", "OrganizationId" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                DELETE FROM "organization_role_permissions" AS role_permission
                USING "organization_roles" AS role
                WHERE role_permission."OrganizationId" = role."OrganizationId"
                    AND role_permission."RoleId" = role."Id"
                    AND role."Code" = 'LOAN_OFFICER'
                    AND role_permission."PermissionCode" = 'loan-applications.assess-late-fee';
                """);
            migrationBuilder.DropForeignKey(
                name: "FK_loan_accounts_chart_of_accounts_LateFeeIncomeAccountId_Orga~",
                table: "loan_accounts");

            migrationBuilder.DropForeignKey(
                name: "FK_loan_products_chart_of_accounts_LateFeeIncomeAccountId_Orga~",
                table: "loan_products");

            migrationBuilder.DropIndex(
                name: "IX_loan_products_LateFeeIncomeAccountId_OrganizationId",
                table: "loan_products");

            migrationBuilder.DropIndex(
                name: "IX_loan_accounts_LateFeeIncomeAccountId_OrganizationId",
                table: "loan_accounts");

            migrationBuilder.DropColumn(
                name: "LateFeeIncomeAccountId",
                table: "loan_products");

            migrationBuilder.DropColumn(
                name: "LateFeePercent",
                table: "loan_application_repayment_schedules");

            migrationBuilder.DropColumn(
                name: "LateFeeAmount",
                table: "loan_application_repayment_installments");

            migrationBuilder.DropColumn(
                name: "LateFeeIncomeAccountId",
                table: "loan_accounts");
        }
    }
}
