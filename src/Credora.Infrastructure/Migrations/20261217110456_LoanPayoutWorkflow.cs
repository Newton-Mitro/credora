using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class LoanPayoutWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "LoanReceivableAccountId",
                table: "loan_products",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ApprovedAt",
                table: "loan_application_disbursement_records",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ApprovedByUserId",
                table: "loan_application_disbursement_records",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BankTransferReference",
                table: "loan_application_disbursement_records",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Channel",
                table: "loan_application_disbursement_records",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DisbursementRequestId",
                table: "loan_application_disbursement_records",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "FundingAccountId",
                table: "loan_application_disbursement_records",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "JournalPostingId",
                table: "loan_application_disbursement_records",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "LoanReceivableAccountId",
                table: "loan_application_disbursement_records",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TellerSessionId",
                table: "loan_application_disbursement_records",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "TransactionDate",
                table: "loan_application_disbursement_records",
                type: "date",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "loan_application_disbursement_requests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    IdempotencyKey = table.Column<Guid>(type: "uuid", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    CurrencyCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    Channel = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    LoanReceivableAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    FundingAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    TellerSessionId = table.Column<Guid>(type: "uuid", nullable: true),
                    BankTransferReference = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    BankTransferDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    RequestedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ResolvedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ResolvedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    RejectionReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    JournalPostingId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loan_application_disbursement_requests", x => x.Id);
                    table.UniqueConstraint("AK_loan_application_disbursement_requests_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_loan_application_disbursement_requests_chart_of_accounts_Fu~",
                        columns: x => new { x.FundingAccountId, x.OrganizationId },
                        principalTable: "chart_of_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_application_disbursement_requests_chart_of_accounts_Lo~",
                        columns: x => new { x.LoanReceivableAccountId, x.OrganizationId },
                        principalTable: "chart_of_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_application_disbursement_requests_journal_postings_Jou~",
                        columns: x => new { x.JournalPostingId, x.OrganizationId },
                        principalTable: "journal_postings",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_application_disbursement_requests_loan_applications_Lo~",
                        columns: x => new { x.LoanApplicationId, x.OrganizationId },
                        principalTable: "loan_applications",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_application_disbursement_requests_teller_sessions_Tell~",
                        columns: x => new { x.TellerSessionId, x.OrganizationId },
                        principalTable: "teller_sessions",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_loan_products_LoanReceivableAccountId_OrganizationId",
                table: "loan_products",
                columns: new[] { "LoanReceivableAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_disbursement_records_DisbursementRequestId~",
                table: "loan_application_disbursement_records",
                columns: new[] { "DisbursementRequestId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_disbursement_records_FundingAccountId_Orga~",
                table: "loan_application_disbursement_records",
                columns: new[] { "FundingAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_disbursement_records_JournalPostingId_Orga~",
                table: "loan_application_disbursement_records",
                columns: new[] { "JournalPostingId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_disbursement_records_LoanReceivableAccount~",
                table: "loan_application_disbursement_records",
                columns: new[] { "LoanReceivableAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_disbursement_records_OrganizationId_Disbur~",
                table: "loan_application_disbursement_records",
                columns: new[] { "OrganizationId", "DisbursementRequestId" },
                unique: true,
                filter: "\"DisbursementRequestId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_disbursement_records_TellerSessionId_Organ~",
                table: "loan_application_disbursement_records",
                columns: new[] { "TellerSessionId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_disbursement_requests_FundingAccountId_Org~",
                table: "loan_application_disbursement_requests",
                columns: new[] { "FundingAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_disbursement_requests_JournalPostingId_Org~",
                table: "loan_application_disbursement_requests",
                columns: new[] { "JournalPostingId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_disbursement_requests_LoanApplicationId_Or~",
                table: "loan_application_disbursement_requests",
                columns: new[] { "LoanApplicationId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_disbursement_requests_LoanReceivableAccoun~",
                table: "loan_application_disbursement_requests",
                columns: new[] { "LoanReceivableAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_disbursement_requests_OrganizationId_Idemp~",
                table: "loan_application_disbursement_requests",
                columns: new[] { "OrganizationId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_disbursement_requests_OrganizationId_Journ~",
                table: "loan_application_disbursement_requests",
                columns: new[] { "OrganizationId", "JournalPostingId" },
                unique: true,
                filter: "\"JournalPostingId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_disbursement_requests_OrganizationId_LoanA~",
                table: "loan_application_disbursement_requests",
                columns: new[] { "OrganizationId", "LoanApplicationId" },
                unique: true,
                filter: "\"Status\" = 'Pending'");

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_disbursement_requests_TellerSessionId_Orga~",
                table: "loan_application_disbursement_requests",
                columns: new[] { "TellerSessionId", "OrganizationId" });

            migrationBuilder.AddForeignKey(
                name: "FK_loan_application_disbursement_records_chart_of_accounts_Fun~",
                table: "loan_application_disbursement_records",
                columns: new[] { "FundingAccountId", "OrganizationId" },
                principalTable: "chart_of_accounts",
                principalColumns: new[] { "Id", "OrganizationId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_loan_application_disbursement_records_chart_of_accounts_Loa~",
                table: "loan_application_disbursement_records",
                columns: new[] { "LoanReceivableAccountId", "OrganizationId" },
                principalTable: "chart_of_accounts",
                principalColumns: new[] { "Id", "OrganizationId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_loan_application_disbursement_records_journal_postings_Jour~",
                table: "loan_application_disbursement_records",
                columns: new[] { "JournalPostingId", "OrganizationId" },
                principalTable: "journal_postings",
                principalColumns: new[] { "Id", "OrganizationId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_loan_application_disbursement_records_loan_application_disb~",
                table: "loan_application_disbursement_records",
                columns: new[] { "DisbursementRequestId", "OrganizationId" },
                principalTable: "loan_application_disbursement_requests",
                principalColumns: new[] { "Id", "OrganizationId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_loan_application_disbursement_records_teller_sessions_Telle~",
                table: "loan_application_disbursement_records",
                columns: new[] { "TellerSessionId", "OrganizationId" },
                principalTable: "teller_sessions",
                principalColumns: new[] { "Id", "OrganizationId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_loan_products_chart_of_accounts_LoanReceivableAccountId_Org~",
                table: "loan_products",
                columns: new[] { "LoanReceivableAccountId", "OrganizationId" },
                principalTable: "chart_of_accounts",
                principalColumns: new[] { "Id", "OrganizationId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.Sql(
                """
                INSERT INTO "organization_role_permissions" ("OrganizationId", "RoleId", "PermissionCode")
                SELECT "OrganizationId", "Id", 'loan-applications.record-disbursement'
                FROM "organization_roles"
                WHERE "Code" = 'LOAN_OFFICER'
                ON CONFLICT ("OrganizationId", "RoleId", "PermissionCode") DO NOTHING;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                DELETE FROM "organization_role_permissions" AS permission
                USING "organization_roles" AS role
                WHERE permission."OrganizationId" = role."OrganizationId"
                    AND permission."RoleId" = role."Id"
                    AND role."Code" = 'LOAN_OFFICER'
                    AND permission."PermissionCode" = 'loan-applications.record-disbursement';
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_loan_application_disbursement_records_chart_of_accounts_Fun~",
                table: "loan_application_disbursement_records");

            migrationBuilder.DropForeignKey(
                name: "FK_loan_application_disbursement_records_chart_of_accounts_Loa~",
                table: "loan_application_disbursement_records");

            migrationBuilder.DropForeignKey(
                name: "FK_loan_application_disbursement_records_journal_postings_Jour~",
                table: "loan_application_disbursement_records");

            migrationBuilder.DropForeignKey(
                name: "FK_loan_application_disbursement_records_loan_application_disb~",
                table: "loan_application_disbursement_records");

            migrationBuilder.DropForeignKey(
                name: "FK_loan_application_disbursement_records_teller_sessions_Telle~",
                table: "loan_application_disbursement_records");

            migrationBuilder.DropForeignKey(
                name: "FK_loan_products_chart_of_accounts_LoanReceivableAccountId_Org~",
                table: "loan_products");

            migrationBuilder.DropTable(
                name: "loan_application_disbursement_requests");

            migrationBuilder.DropIndex(
                name: "IX_loan_products_LoanReceivableAccountId_OrganizationId",
                table: "loan_products");

            migrationBuilder.DropIndex(
                name: "IX_loan_application_disbursement_records_DisbursementRequestId~",
                table: "loan_application_disbursement_records");

            migrationBuilder.DropIndex(
                name: "IX_loan_application_disbursement_records_FundingAccountId_Orga~",
                table: "loan_application_disbursement_records");

            migrationBuilder.DropIndex(
                name: "IX_loan_application_disbursement_records_JournalPostingId_Orga~",
                table: "loan_application_disbursement_records");

            migrationBuilder.DropIndex(
                name: "IX_loan_application_disbursement_records_LoanReceivableAccount~",
                table: "loan_application_disbursement_records");

            migrationBuilder.DropIndex(
                name: "IX_loan_application_disbursement_records_OrganizationId_Disbur~",
                table: "loan_application_disbursement_records");

            migrationBuilder.DropIndex(
                name: "IX_loan_application_disbursement_records_TellerSessionId_Organ~",
                table: "loan_application_disbursement_records");

            migrationBuilder.DropColumn(
                name: "LoanReceivableAccountId",
                table: "loan_products");

            migrationBuilder.DropColumn(
                name: "ApprovedAt",
                table: "loan_application_disbursement_records");

            migrationBuilder.DropColumn(
                name: "ApprovedByUserId",
                table: "loan_application_disbursement_records");

            migrationBuilder.DropColumn(
                name: "BankTransferReference",
                table: "loan_application_disbursement_records");

            migrationBuilder.DropColumn(
                name: "Channel",
                table: "loan_application_disbursement_records");

            migrationBuilder.DropColumn(
                name: "DisbursementRequestId",
                table: "loan_application_disbursement_records");

            migrationBuilder.DropColumn(
                name: "FundingAccountId",
                table: "loan_application_disbursement_records");

            migrationBuilder.DropColumn(
                name: "JournalPostingId",
                table: "loan_application_disbursement_records");

            migrationBuilder.DropColumn(
                name: "LoanReceivableAccountId",
                table: "loan_application_disbursement_records");

            migrationBuilder.DropColumn(
                name: "TellerSessionId",
                table: "loan_application_disbursement_records");

            migrationBuilder.DropColumn(
                name: "TransactionDate",
                table: "loan_application_disbursement_records");
        }
    }
}
