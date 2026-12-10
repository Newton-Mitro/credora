using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RecordTellerDepositCashTransactions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "DepositLiabilityAccountId",
                table: "deposit_products",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CashAccountId",
                table: "branches",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "deposit_cash_transactions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DepositAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    TellerSessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    CashAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    DepositLiabilityAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    IdempotencyKey = table.Column<Guid>(type: "uuid", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Reference = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    RecordedById = table.Column<Guid>(type: "uuid", nullable: false),
                    ResolvedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ResolvedById = table.Column<Guid>(type: "uuid", nullable: true),
                    RejectionReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    JournalPostingId = table.Column<Guid>(type: "uuid", nullable: true),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_deposit_cash_transactions", x => x.Id);
                    table.UniqueConstraint("AK_deposit_cash_transactions_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.CheckConstraint("CK_deposit_cash_transactions_amount", "\"Amount\" > 0");
                    table.CheckConstraint("CK_deposit_cash_transactions_resolution", "(\"Status\" = 'PendingApproval' AND \"ResolvedAt\" IS NULL AND \"ResolvedById\" IS NULL AND \"JournalPostingId\" IS NULL AND \"RejectionReason\" IS NULL) OR (\"Status\" = 'Posted' AND \"ResolvedAt\" IS NOT NULL AND \"ResolvedById\" IS NOT NULL AND \"JournalPostingId\" IS NOT NULL AND \"RejectionReason\" IS NULL) OR (\"Status\" = 'Rejected' AND \"ResolvedAt\" IS NOT NULL AND \"ResolvedById\" IS NOT NULL AND \"JournalPostingId\" IS NULL AND \"RejectionReason\" IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_deposit_cash_transactions_chart_of_accounts_CashAccountId_O~",
                        columns: x => new { x.CashAccountId, x.OrganizationId },
                        principalTable: "chart_of_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_deposit_cash_transactions_chart_of_accounts_DepositLiabilit~",
                        columns: x => new { x.DepositLiabilityAccountId, x.OrganizationId },
                        principalTable: "chart_of_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_deposit_cash_transactions_deposit_accounts_DepositAccountId~",
                        columns: x => new { x.DepositAccountId, x.OrganizationId },
                        principalTable: "deposit_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_deposit_cash_transactions_journal_postings_JournalPostingId~",
                        columns: x => new { x.JournalPostingId, x.OrganizationId },
                        principalTable: "journal_postings",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_deposit_cash_transactions_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_deposit_cash_transactions_teller_sessions_TellerSessionId_O~",
                        columns: x => new { x.TellerSessionId, x.OrganizationId },
                        principalTable: "teller_sessions",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_deposit_products_DepositLiabilityAccountId_OrganizationId",
                table: "deposit_products",
                columns: new[] { "DepositLiabilityAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_branches_CashAccountId_OrganizationId",
                table: "branches",
                columns: new[] { "CashAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_deposit_cash_transactions_CashAccountId_OrganizationId",
                table: "deposit_cash_transactions",
                columns: new[] { "CashAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_deposit_cash_transactions_DepositAccountId_OrganizationId",
                table: "deposit_cash_transactions",
                columns: new[] { "DepositAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_deposit_cash_transactions_DepositLiabilityAccountId_Organiz~",
                table: "deposit_cash_transactions",
                columns: new[] { "DepositLiabilityAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_deposit_cash_transactions_JournalPostingId_OrganizationId",
                table: "deposit_cash_transactions",
                columns: new[] { "JournalPostingId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_deposit_cash_transactions_OrganizationId_IdempotencyKey",
                table: "deposit_cash_transactions",
                columns: new[] { "OrganizationId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_deposit_cash_transactions_OrganizationId_JournalPostingId",
                table: "deposit_cash_transactions",
                columns: new[] { "OrganizationId", "JournalPostingId" },
                unique: true,
                filter: "\"JournalPostingId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_deposit_cash_transactions_OrganizationId_Reference",
                table: "deposit_cash_transactions",
                columns: new[] { "OrganizationId", "Reference" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_deposit_cash_transactions_OrganizationId_TellerSessionId_St~",
                table: "deposit_cash_transactions",
                columns: new[] { "OrganizationId", "TellerSessionId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_deposit_cash_transactions_TellerSessionId_OrganizationId",
                table: "deposit_cash_transactions",
                columns: new[] { "TellerSessionId", "OrganizationId" });

            migrationBuilder.AddForeignKey(
                name: "FK_branches_chart_of_accounts_CashAccountId_OrganizationId",
                table: "branches",
                columns: new[] { "CashAccountId", "OrganizationId" },
                principalTable: "chart_of_accounts",
                principalColumns: new[] { "Id", "OrganizationId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_deposit_products_chart_of_accounts_DepositLiabilityAccountI~",
                table: "deposit_products",
                columns: new[] { "DepositLiabilityAccountId", "OrganizationId" },
                principalTable: "chart_of_accounts",
                principalColumns: new[] { "Id", "OrganizationId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.Sql("""
                CREATE FUNCTION prevent_resolved_deposit_cash_transaction_mutation() RETURNS trigger
                LANGUAGE plpgsql
                AS $function$
                BEGIN
                    IF TG_OP = 'DELETE' OR OLD."Status" <> 'PendingApproval' THEN
                        RAISE EXCEPTION 'Resolved deposit cash transactions are immutable';
                    END IF;
                    IF NEW."Status" NOT IN ('Posted', 'Rejected') OR
                       NEW."OrganizationId" IS DISTINCT FROM OLD."OrganizationId" OR
                       NEW."DepositAccountId" IS DISTINCT FROM OLD."DepositAccountId" OR
                       NEW."TellerSessionId" IS DISTINCT FROM OLD."TellerSessionId" OR
                       NEW."CashAccountId" IS DISTINCT FROM OLD."CashAccountId" OR
                       NEW."DepositLiabilityAccountId" IS DISTINCT FROM OLD."DepositLiabilityAccountId" OR
                       NEW."IdempotencyKey" IS DISTINCT FROM OLD."IdempotencyKey" OR
                       NEW."Amount" IS DISTINCT FROM OLD."Amount" OR
                       NEW."Type" IS DISTINCT FROM OLD."Type" OR
                       NEW."Reference" IS DISTINCT FROM OLD."Reference" OR
                       NEW."Notes" IS DISTINCT FROM OLD."Notes" OR
                       NEW."RecordedAt" IS DISTINCT FROM OLD."RecordedAt" OR
                       NEW."RecordedById" IS DISTINCT FROM OLD."RecordedById" OR
                       NEW."CreatedAt" IS DISTINCT FROM OLD."CreatedAt" OR
                       NEW."CreatedById" IS DISTINCT FROM OLD."CreatedById" THEN
                        RAISE EXCEPTION 'Deposit cash transaction details are immutable';
                    END IF;
                    RETURN NEW;
                END;
                $function$;

                CREATE TRIGGER prevent_resolved_deposit_cash_transaction_mutation
                BEFORE UPDATE OR DELETE ON deposit_cash_transactions
                FOR EACH ROW EXECUTE FUNCTION prevent_resolved_deposit_cash_transaction_mutation();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS prevent_resolved_deposit_cash_transaction_mutation ON deposit_cash_transactions;
                DROP FUNCTION IF EXISTS prevent_resolved_deposit_cash_transaction_mutation();
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_branches_chart_of_accounts_CashAccountId_OrganizationId",
                table: "branches");

            migrationBuilder.DropForeignKey(
                name: "FK_deposit_products_chart_of_accounts_DepositLiabilityAccountI~",
                table: "deposit_products");

            migrationBuilder.DropTable(
                name: "deposit_cash_transactions");

            migrationBuilder.DropIndex(
                name: "IX_deposit_products_DepositLiabilityAccountId_OrganizationId",
                table: "deposit_products");

            migrationBuilder.DropIndex(
                name: "IX_branches_CashAccountId_OrganizationId",
                table: "branches");

            migrationBuilder.DropColumn(
                name: "DepositLiabilityAccountId",
                table: "deposit_products");

            migrationBuilder.DropColumn(
                name: "CashAccountId",
                table: "branches");
        }
    }
}
