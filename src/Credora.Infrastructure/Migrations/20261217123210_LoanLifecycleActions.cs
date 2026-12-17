using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class LoanLifecycleActions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                INSERT INTO "organization_role_permissions" ("OrganizationId", "RoleId", "PermissionCode")
                SELECT role."OrganizationId", role."Id", grants."PermissionCode"
                FROM "organization_roles" AS role
                INNER JOIN (
                    VALUES
                        ('BRANCH_MANAGER', 'loan-applications.manage-lifecycle'),
                        ('FINANCE_MANAGER', 'loan-applications.manage-lifecycle')
                ) AS grants("RoleCode", "PermissionCode")
                    ON role."Code" = grants."RoleCode"
                ON CONFLICT ("OrganizationId", "RoleId", "PermissionCode") DO NOTHING;
                """);

            migrationBuilder.AddColumn<Guid>(
                name: "WriteOffExpenseAccountId",
                table: "loan_products",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "WriteOffExpenseAccountId",
                table: "loan_accounts",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "loan_account_lifecycle_actions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    IdempotencyKey = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    EffectiveDate = table.Column<DateOnly>(type: "date", nullable: false),
                    FundingAccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    RequestedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ApprovedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ApprovedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ApprovalNotes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    JournalPostingId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loan_account_lifecycle_actions", x => x.Id);
                    table.UniqueConstraint("AK_loan_account_lifecycle_actions_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_loan_account_lifecycle_actions_loan_accounts_LoanAccountId_~",
                        columns: x => new { x.LoanAccountId, x.OrganizationId },
                        principalTable: "loan_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_account_lifecycle_actions_loan_applications_LoanApplic~",
                        columns: x => new { x.LoanApplicationId, x.OrganizationId },
                        principalTable: "loan_applications",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_loan_products_WriteOffExpenseAccountId_OrganizationId",
                table: "loan_products",
                columns: new[] { "WriteOffExpenseAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_accounts_WriteOffExpenseAccountId_OrganizationId",
                table: "loan_accounts",
                columns: new[] { "WriteOffExpenseAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_account_lifecycle_actions_LoanAccountId_OrganizationId",
                table: "loan_account_lifecycle_actions",
                columns: new[] { "LoanAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_account_lifecycle_actions_LoanApplicationId_Organizati~",
                table: "loan_account_lifecycle_actions",
                columns: new[] { "LoanApplicationId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_account_lifecycle_actions_OrganizationId_LoanAccountId~",
                table: "loan_account_lifecycle_actions",
                columns: new[] { "OrganizationId", "LoanAccountId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_account_lifecycle_actions_OrganizationId_LoanApplicati~",
                table: "loan_account_lifecycle_actions",
                columns: new[] { "OrganizationId", "LoanApplicationId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_loan_accounts_chart_of_accounts_WriteOffExpenseAccountId_Or~",
                table: "loan_accounts",
                columns: new[] { "WriteOffExpenseAccountId", "OrganizationId" },
                principalTable: "chart_of_accounts",
                principalColumns: new[] { "Id", "OrganizationId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_loan_products_chart_of_accounts_WriteOffExpenseAccountId_Or~",
                table: "loan_products",
                columns: new[] { "WriteOffExpenseAccountId", "OrganizationId" },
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
                    AND role_permission."PermissionCode" = 'loan-applications.manage-lifecycle';
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_loan_accounts_chart_of_accounts_WriteOffExpenseAccountId_Or~",
                table: "loan_accounts");

            migrationBuilder.DropForeignKey(
                name: "FK_loan_products_chart_of_accounts_WriteOffExpenseAccountId_Or~",
                table: "loan_products");

            migrationBuilder.DropTable(
                name: "loan_account_lifecycle_actions");

            migrationBuilder.DropIndex(
                name: "IX_loan_products_WriteOffExpenseAccountId_OrganizationId",
                table: "loan_products");

            migrationBuilder.DropIndex(
                name: "IX_loan_accounts_WriteOffExpenseAccountId_OrganizationId",
                table: "loan_accounts");

            migrationBuilder.DropColumn(
                name: "WriteOffExpenseAccountId",
                table: "loan_products");

            migrationBuilder.DropColumn(
                name: "WriteOffExpenseAccountId",
                table: "loan_accounts");
        }
    }
}
