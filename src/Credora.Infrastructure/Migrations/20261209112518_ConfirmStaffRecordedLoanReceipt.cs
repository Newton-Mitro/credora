using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ConfirmStaffRecordedLoanReceipt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_loan_application_repayment_entries_Id_OrganizationId",
                table: "loan_application_repayment_entries",
                columns: new[] { "Id", "OrganizationId" });

            migrationBuilder.CreateTable(
                name: "loan_application_repayment_receipt_confirmations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RepaymentEntryId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConfirmedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConfirmedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    EvidenceNotes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loan_application_repayment_receipt_confirmations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_loan_application_repayment_receipt_confirmations_loan_appli~",
                        columns: x => new { x.RepaymentEntryId, x.OrganizationId },
                        principalTable: "loan_application_repayment_entries",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_repayment_receipt_confirmations_Organizati~",
                table: "loan_application_repayment_receipt_confirmations",
                columns: new[] { "OrganizationId", "ConfirmedByUserId", "ConfirmedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_repayment_receipt_confirmations_RepaymentE~",
                table: "loan_application_repayment_receipt_confirmations",
                columns: new[] { "RepaymentEntryId", "OrganizationId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "loan_application_repayment_receipt_confirmations");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_loan_application_repayment_entries_Id_OrganizationId",
                table: "loan_application_repayment_entries");
        }
    }
}
