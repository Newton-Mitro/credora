using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class LoanServicingAccount : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "loan_accounts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanProductPolicyVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccountReference = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CurrencyCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    DisbursedPrincipal = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    PrincipalOutstanding = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    AccruedInterest = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    OutstandingCharges = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    OpenedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    OpenedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loan_accounts", x => x.Id);
                    table.UniqueConstraint("AK_loan_accounts_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_loan_accounts_branches_BranchId_OrganizationId",
                        columns: x => new { x.BranchId, x.OrganizationId },
                        principalTable: "branches",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_accounts_customers_CustomerId_OrganizationId",
                        columns: x => new { x.CustomerId, x.OrganizationId },
                        principalTable: "customers",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_accounts_loan_applications_LoanApplicationId_Organizat~",
                        columns: x => new { x.LoanApplicationId, x.OrganizationId },
                        principalTable: "loan_applications",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_accounts_loan_product_policy_versions_LoanProductPolic~",
                        columns: x => new { x.LoanProductPolicyVersionId, x.OrganizationId, x.LoanProductId },
                        principalTable: "loan_product_policy_versions",
                        principalColumns: new[] { "Id", "OrganizationId", "LoanProductId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_accounts_loan_products_LoanProductId_OrganizationId",
                        columns: x => new { x.LoanProductId, x.OrganizationId },
                        principalTable: "loan_products",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "loan_account_subledger_entries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanApplicationDisbursementRequestId = table.Column<Guid>(type: "uuid", nullable: true),
                    IdempotencyKey = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    PrincipalDelta = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    InterestDelta = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    ChargesDelta = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    CurrencyCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    TransactionDate = table.Column<DateOnly>(type: "date", nullable: false),
                    JournalPostingId = table.Column<Guid>(type: "uuid", nullable: false),
                    PostedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    PostedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loan_account_subledger_entries", x => x.Id);
                    table.UniqueConstraint("AK_loan_account_subledger_entries_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_loan_account_subledger_entries_journal_postings_JournalPost~",
                        columns: x => new { x.JournalPostingId, x.OrganizationId },
                        principalTable: "journal_postings",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_account_subledger_entries_loan_accounts_LoanAccountId_~",
                        columns: x => new { x.LoanAccountId, x.OrganizationId },
                        principalTable: "loan_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_account_subledger_entries_loan_application_disbursemen~",
                        columns: x => new { x.LoanApplicationDisbursementRequestId, x.OrganizationId },
                        principalTable: "loan_application_disbursement_requests",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_loan_account_subledger_entries_JournalPostingId_Organizatio~",
                table: "loan_account_subledger_entries",
                columns: new[] { "JournalPostingId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_account_subledger_entries_LoanAccountId_OrganizationId",
                table: "loan_account_subledger_entries",
                columns: new[] { "LoanAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_account_subledger_entries_LoanApplicationDisbursementR~",
                table: "loan_account_subledger_entries",
                columns: new[] { "LoanApplicationDisbursementRequestId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_account_subledger_entries_OrganizationId_IdempotencyKey",
                table: "loan_account_subledger_entries",
                columns: new[] { "OrganizationId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_loan_account_subledger_entries_OrganizationId_JournalPostin~",
                table: "loan_account_subledger_entries",
                columns: new[] { "OrganizationId", "JournalPostingId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_loan_account_subledger_entries_OrganizationId_LoanApplicati~",
                table: "loan_account_subledger_entries",
                columns: new[] { "OrganizationId", "LoanApplicationDisbursementRequestId" },
                unique: true,
                filter: "\"LoanApplicationDisbursementRequestId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_loan_accounts_BranchId_OrganizationId",
                table: "loan_accounts",
                columns: new[] { "BranchId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_accounts_CustomerId_OrganizationId",
                table: "loan_accounts",
                columns: new[] { "CustomerId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_accounts_LoanApplicationId_OrganizationId",
                table: "loan_accounts",
                columns: new[] { "LoanApplicationId", "OrganizationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_loan_accounts_LoanProductId_OrganizationId",
                table: "loan_accounts",
                columns: new[] { "LoanProductId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_accounts_LoanProductPolicyVersionId_OrganizationId_Loa~",
                table: "loan_accounts",
                columns: new[] { "LoanProductPolicyVersionId", "OrganizationId", "LoanProductId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_accounts_OrganizationId_AccountReference",
                table: "loan_accounts",
                columns: new[] { "OrganizationId", "AccountReference" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_loan_accounts_OrganizationId_CustomerId_OpenedAt",
                table: "loan_accounts",
                columns: new[] { "OrganizationId", "CustomerId", "OpenedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_accounts_OrganizationId_LoanApplicationId",
                table: "loan_accounts",
                columns: new[] { "OrganizationId", "LoanApplicationId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "loan_account_subledger_entries");

            migrationBuilder.DropTable(
                name: "loan_accounts");
        }
    }
}
