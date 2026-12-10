using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddJournalVoucherReversals : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ReversalOfPostingId",
                table: "journal_vouchers",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReversalReason",
                table: "journal_vouchers",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_journal_vouchers_OrganizationId_ReversalOfPostingId",
                table: "journal_vouchers",
                columns: new[] { "OrganizationId", "ReversalOfPostingId" },
                unique: true,
                filter: "\"ReversalOfPostingId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_journal_vouchers_ReversalOfPostingId_OrganizationId",
                table: "journal_vouchers",
                columns: new[] { "ReversalOfPostingId", "OrganizationId" });

            migrationBuilder.AddForeignKey(
                name: "FK_journal_vouchers_journal_postings_ReversalOfPostingId_Organ~",
                table: "journal_vouchers",
                columns: new[] { "ReversalOfPostingId", "OrganizationId" },
                principalTable: "journal_postings",
                principalColumns: new[] { "Id", "OrganizationId" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_journal_vouchers_journal_postings_ReversalOfPostingId_Organ~",
                table: "journal_vouchers");

            migrationBuilder.DropIndex(
                name: "IX_journal_vouchers_OrganizationId_ReversalOfPostingId",
                table: "journal_vouchers");

            migrationBuilder.DropIndex(
                name: "IX_journal_vouchers_ReversalOfPostingId_OrganizationId",
                table: "journal_vouchers");

            migrationBuilder.DropColumn(
                name: "ReversalOfPostingId",
                table: "journal_vouchers");

            migrationBuilder.DropColumn(
                name: "ReversalReason",
                table: "journal_vouchers");
        }
    }
}
