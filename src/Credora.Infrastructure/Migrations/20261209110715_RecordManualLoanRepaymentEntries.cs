using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RecordManualLoanRepaymentEntries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_loan_application_repayment_installments_Id_OrganizationId",
                table: "loan_application_repayment_installments",
                columns: new[] { "Id", "OrganizationId" });

            migrationBuilder.CreateTable(
                name: "loan_application_repayment_entries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    InstallmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    IdempotencyKey = table.Column<Guid>(type: "uuid", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    PaymentDate = table.Column<DateOnly>(type: "date", nullable: false),
                    RecordedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loan_application_repayment_entries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_loan_application_repayment_entries_loan_application_repayme~",
                        columns: x => new { x.InstallmentId, x.OrganizationId },
                        principalTable: "loan_application_repayment_installments",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_application_repayment_entries_loan_applications_LoanAp~",
                        columns: x => new { x.LoanApplicationId, x.OrganizationId },
                        principalTable: "loan_applications",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_repayment_entries_InstallmentId_Organizati~",
                table: "loan_application_repayment_entries",
                columns: new[] { "InstallmentId", "OrganizationId", "PaymentDate" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_repayment_entries_LoanApplicationId_Organi~",
                table: "loan_application_repayment_entries",
                columns: new[] { "LoanApplicationId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_repayment_entries_OrganizationId_LoanAppli~",
                table: "loan_application_repayment_entries",
                columns: new[] { "OrganizationId", "LoanApplicationId", "IdempotencyKey" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "loan_application_repayment_entries");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_loan_application_repayment_installments_Id_OrganizationId",
                table: "loan_application_repayment_installments");
        }
    }
}
