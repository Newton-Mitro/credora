using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class PostJournalVouchersToLedger : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_journal_voucher_lines_Id_OrganizationId",
                table: "journal_voucher_lines",
                columns: new[] { "Id", "OrganizationId" });

            migrationBuilder.CreateTable(
                name: "journal_postings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    JournalVoucherId = table.Column<Guid>(type: "uuid", nullable: false),
                    PostingDate = table.Column<DateOnly>(type: "date", nullable: false),
                    PostedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    PostedById = table.Column<Guid>(type: "uuid", nullable: false),
                    IdempotencyKey = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_journal_postings", x => x.Id);
                    table.UniqueConstraint("AK_journal_postings_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_journal_postings_journal_vouchers_JournalVoucherId_Organiza~",
                        columns: x => new { x.JournalVoucherId, x.OrganizationId },
                        principalTable: "journal_vouchers",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_journal_postings_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "journal_ledger_entries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    JournalPostingId = table.Column<Guid>(type: "uuid", nullable: false),
                    JournalVoucherLineId = table.Column<Guid>(type: "uuid", nullable: false),
                    ChartOfAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    Side = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Description = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_journal_ledger_entries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_journal_ledger_entries_chart_of_accounts_ChartOfAccountId_O~",
                        columns: x => new { x.ChartOfAccountId, x.OrganizationId },
                        principalTable: "chart_of_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_journal_ledger_entries_journal_postings_JournalPostingId_Or~",
                        columns: x => new { x.JournalPostingId, x.OrganizationId },
                        principalTable: "journal_postings",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_journal_ledger_entries_journal_voucher_lines_JournalVoucher~",
                        columns: x => new { x.JournalVoucherLineId, x.OrganizationId },
                        principalTable: "journal_voucher_lines",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_journal_ledger_entries_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_journal_ledger_entries_ChartOfAccountId_OrganizationId",
                table: "journal_ledger_entries",
                columns: new[] { "ChartOfAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_journal_ledger_entries_JournalPostingId_OrganizationId",
                table: "journal_ledger_entries",
                columns: new[] { "JournalPostingId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_journal_ledger_entries_JournalVoucherLineId_OrganizationId",
                table: "journal_ledger_entries",
                columns: new[] { "JournalVoucherLineId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_journal_ledger_entries_OrganizationId_ChartOfAccountId",
                table: "journal_ledger_entries",
                columns: new[] { "OrganizationId", "ChartOfAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_journal_ledger_entries_OrganizationId_JournalVoucherLineId",
                table: "journal_ledger_entries",
                columns: new[] { "OrganizationId", "JournalVoucherLineId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_journal_postings_JournalVoucherId_OrganizationId",
                table: "journal_postings",
                columns: new[] { "JournalVoucherId", "OrganizationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_journal_postings_OrganizationId_IdempotencyKey",
                table: "journal_postings",
                columns: new[] { "OrganizationId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_journal_postings_OrganizationId_JournalVoucherId",
                table: "journal_postings",
                columns: new[] { "OrganizationId", "JournalVoucherId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_journal_postings_OrganizationId_PostingDate",
                table: "journal_postings",
                columns: new[] { "OrganizationId", "PostingDate" });

            migrationBuilder.Sql("""
                CREATE FUNCTION prevent_posted_journal_mutation() RETURNS trigger
                LANGUAGE plpgsql
                AS $function$
                BEGIN
                    IF TG_TABLE_NAME = 'journal_vouchers' AND OLD."Status" = 'Posted' THEN
                        RAISE EXCEPTION 'Posted journal vouchers are immutable';
                    ELSIF TG_TABLE_NAME = 'journal_voucher_lines' AND EXISTS (
                        SELECT 1
                        FROM journal_ledger_entries
                        WHERE "JournalVoucherLineId" = OLD."Id"
                          AND "OrganizationId" = OLD."OrganizationId"
                    ) THEN
                        RAISE EXCEPTION 'Posted journal voucher lines are immutable';
                    ELSIF TG_TABLE_NAME IN ('journal_postings', 'journal_ledger_entries') THEN
                        RAISE EXCEPTION 'Posted journal records are immutable';
                    END IF;
                    RETURN OLD;
                END;
                $function$;

                CREATE TRIGGER prevent_posted_voucher_mutation
                BEFORE UPDATE OR DELETE ON journal_vouchers
                FOR EACH ROW EXECUTE FUNCTION prevent_posted_journal_mutation();

                CREATE TRIGGER prevent_posted_voucher_line_mutation
                BEFORE UPDATE OR DELETE ON journal_voucher_lines
                FOR EACH ROW EXECUTE FUNCTION prevent_posted_journal_mutation();

                CREATE TRIGGER prevent_posting_mutation
                BEFORE UPDATE OR DELETE ON journal_postings
                FOR EACH ROW EXECUTE FUNCTION prevent_posted_journal_mutation();

                CREATE TRIGGER prevent_ledger_entry_mutation
                BEFORE UPDATE OR DELETE ON journal_ledger_entries
                FOR EACH ROW EXECUTE FUNCTION prevent_posted_journal_mutation();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS prevent_ledger_entry_mutation ON journal_ledger_entries;
                DROP TRIGGER IF EXISTS prevent_posting_mutation ON journal_postings;
                DROP TRIGGER IF EXISTS prevent_posted_voucher_line_mutation ON journal_voucher_lines;
                DROP TRIGGER IF EXISTS prevent_posted_voucher_mutation ON journal_vouchers;
                DROP FUNCTION IF EXISTS prevent_posted_journal_mutation();
                """);

            migrationBuilder.DropTable(
                name: "journal_ledger_entries");

            migrationBuilder.DropTable(
                name: "journal_postings");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_journal_voucher_lines_Id_OrganizationId",
                table: "journal_voucher_lines");
        }
    }
}
