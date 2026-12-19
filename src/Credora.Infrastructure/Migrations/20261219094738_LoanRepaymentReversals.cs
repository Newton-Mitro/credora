using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class LoanRepaymentReversals : Migration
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
                        ('BRANCH_MANAGER', 'loan-applications.reverse-repayment'),
                        ('FINANCE_MANAGER', 'loan-applications.reverse-repayment')
                ) AS grants("RoleCode", "PermissionCode")
                    ON role."Code" = grants."RoleCode"
                ON CONFLICT ("OrganizationId", "RoleId", "PermissionCode") DO NOTHING;
                """);

            migrationBuilder.DropIndex(
                name: "IX_loan_account_subledger_entries_OrganizationId_RepaymentEntr~",
                table: "loan_account_subledger_entries");

            migrationBuilder.AddColumn<bool>(
                name: "IsReversed",
                table: "loan_application_repayment_entries",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "ReversalJournalPostingId",
                table: "loan_application_repayment_entries",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ReversedAt",
                table: "loan_application_repayment_entries",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ReversedByUserId",
                table: "loan_application_repayment_entries",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "loan_application_repayment_reversals",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    RepaymentEntryId = table.Column<Guid>(type: "uuid", nullable: false),
                    IdempotencyKey = table.Column<Guid>(type: "uuid", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    ReversalDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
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
                    table.PrimaryKey("PK_loan_application_repayment_reversals", x => x.Id);
                    table.UniqueConstraint("AK_loan_application_repayment_reversals_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_loan_application_repayment_reversals_loan_application_repay~",
                        columns: x => new { x.RepaymentEntryId, x.OrganizationId },
                        principalTable: "loan_application_repayment_entries",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_application_repayment_reversals_loan_applications_Loan~",
                        columns: x => new { x.LoanApplicationId, x.OrganizationId },
                        principalTable: "loan_applications",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_loan_account_subledger_entries_OrganizationId_RepaymentEntr~",
                table: "loan_account_subledger_entries",
                columns: new[] { "OrganizationId", "RepaymentEntryId", "Type" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_repayment_reversals_LoanApplicationId_Orga~",
                table: "loan_application_repayment_reversals",
                columns: new[] { "LoanApplicationId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_repayment_reversals_OrganizationId_LoanApp~",
                table: "loan_application_repayment_reversals",
                columns: new[] { "OrganizationId", "LoanApplicationId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_repayment_reversals_OrganizationId_Repayme~",
                table: "loan_application_repayment_reversals",
                columns: new[] { "OrganizationId", "RepaymentEntryId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_repayment_reversals_RepaymentEntryId_Organ~",
                table: "loan_application_repayment_reversals",
                columns: new[] { "RepaymentEntryId", "OrganizationId" });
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
                    AND role_permission."PermissionCode" = 'loan-applications.reverse-repayment';
                """);

            migrationBuilder.DropTable(
                name: "loan_application_repayment_reversals");

            migrationBuilder.DropIndex(
                name: "IX_loan_account_subledger_entries_OrganizationId_RepaymentEntr~",
                table: "loan_account_subledger_entries");

            migrationBuilder.DropColumn(
                name: "IsReversed",
                table: "loan_application_repayment_entries");

            migrationBuilder.DropColumn(
                name: "ReversalJournalPostingId",
                table: "loan_application_repayment_entries");

            migrationBuilder.DropColumn(
                name: "ReversedAt",
                table: "loan_application_repayment_entries");

            migrationBuilder.DropColumn(
                name: "ReversedByUserId",
                table: "loan_application_repayment_entries");

            migrationBuilder.CreateIndex(
                name: "IX_loan_account_subledger_entries_OrganizationId_RepaymentEntr~",
                table: "loan_account_subledger_entries",
                columns: new[] { "OrganizationId", "RepaymentEntryId" },
                unique: true,
                filter: "\"RepaymentEntryId\" IS NOT NULL");
        }
    }
}
