using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RecordManualLoanEligibilityAssessments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_loan_applications_Id_OrganizationId",
                table: "loan_applications",
                columns: new[] { "Id", "OrganizationId" });

            migrationBuilder.CreateTable(
                name: "loan_eligibility_assessments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Decision = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    ReviewerUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loan_eligibility_assessments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_loan_eligibility_assessments_loan_applications_LoanApplicat~",
                        columns: x => new { x.LoanApplicationId, x.OrganizationId },
                        principalTable: "loan_applications",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_loan_eligibility_assessments_LoanApplicationId_Organization~",
                table: "loan_eligibility_assessments",
                columns: new[] { "LoanApplicationId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_eligibility_assessments_OrganizationId_LoanApplication~",
                table: "loan_eligibility_assessments",
                columns: new[] { "OrganizationId", "LoanApplicationId", "AssessedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "loan_eligibility_assessments");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_loan_applications_Id_OrganizationId",
                table: "loan_applications");
        }
    }
}
