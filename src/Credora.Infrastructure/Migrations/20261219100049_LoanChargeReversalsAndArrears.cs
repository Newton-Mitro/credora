using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class LoanChargeReversalsAndArrears : Migration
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
                        ('BRANCH_MANAGER', 'loan-applications.reverse-charge'),
                        ('FINANCE_MANAGER', 'loan-applications.reverse-charge')
                ) AS grants("RoleCode", "PermissionCode")
                    ON role."Code" = grants."RoleCode"
                ON CONFLICT ("OrganizationId", "RoleId", "PermissionCode") DO NOTHING;
                """);

            migrationBuilder.CreateTable(
                name: "loan_arrears_snapshots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    SnapshotDate = table.Column<DateOnly>(type: "date", nullable: false),
                    PrincipalOverdue = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    InterestOverdue = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    ChargesOverdue = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    DaysPastDue = table.Column<int>(type: "integer", nullable: false),
                    ArrearsBucket = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loan_arrears_snapshots", x => x.Id);
                    table.UniqueConstraint("AK_loan_arrears_snapshots_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_loan_arrears_snapshots_loan_accounts_LoanAccountId_Organiza~",
                        columns: x => new { x.LoanAccountId, x.OrganizationId },
                        principalTable: "loan_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_arrears_snapshots_loan_applications_LoanApplicationId_~",
                        columns: x => new { x.LoanApplicationId, x.OrganizationId },
                        principalTable: "loan_applications",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "loan_charge_reversals",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    RepaymentInstallmentId = table.Column<Guid>(type: "uuid", nullable: false),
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
                    table.PrimaryKey("PK_loan_charge_reversals", x => x.Id);
                    table.UniqueConstraint("AK_loan_charge_reversals_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_loan_charge_reversals_loan_accounts_LoanAccountId_Organizat~",
                        columns: x => new { x.LoanAccountId, x.OrganizationId },
                        principalTable: "loan_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_charge_reversals_loan_application_repayment_installmen~",
                        columns: x => new { x.RepaymentInstallmentId, x.OrganizationId },
                        principalTable: "loan_application_repayment_installments",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_charge_reversals_loan_applications_LoanApplicationId_O~",
                        columns: x => new { x.LoanApplicationId, x.OrganizationId },
                        principalTable: "loan_applications",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_loan_arrears_snapshots_LoanAccountId_OrganizationId",
                table: "loan_arrears_snapshots",
                columns: new[] { "LoanAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_arrears_snapshots_LoanApplicationId_OrganizationId",
                table: "loan_arrears_snapshots",
                columns: new[] { "LoanApplicationId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_arrears_snapshots_OrganizationId_LoanAccountId_Snapsho~",
                table: "loan_arrears_snapshots",
                columns: new[] { "OrganizationId", "LoanAccountId", "SnapshotDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_loan_arrears_snapshots_OrganizationId_SnapshotDate_ArrearsB~",
                table: "loan_arrears_snapshots",
                columns: new[] { "OrganizationId", "SnapshotDate", "ArrearsBucket" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_charge_reversals_LoanAccountId_OrganizationId",
                table: "loan_charge_reversals",
                columns: new[] { "LoanAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_charge_reversals_LoanApplicationId_OrganizationId",
                table: "loan_charge_reversals",
                columns: new[] { "LoanApplicationId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_charge_reversals_OrganizationId_LoanApplicationId_Idem~",
                table: "loan_charge_reversals",
                columns: new[] { "OrganizationId", "LoanApplicationId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_loan_charge_reversals_RepaymentInstallmentId_OrganizationId",
                table: "loan_charge_reversals",
                columns: new[] { "RepaymentInstallmentId", "OrganizationId" });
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
                    AND role_permission."PermissionCode" = 'loan-applications.reverse-charge';
                """);

            migrationBuilder.DropTable(
                name: "loan_arrears_snapshots");

            migrationBuilder.DropTable(
                name: "loan_charge_reversals");
        }
    }
}
