using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RecordLoanRestructuringRequests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "loan_application_restructuring_requests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    IdempotencyKey = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    RequestNotes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loan_application_restructuring_requests", x => x.Id);
                    table.UniqueConstraint("AK_loan_application_restructuring_requests_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_loan_application_restructuring_requests_loan_applications_L~",
                        columns: x => new { x.LoanApplicationId, x.OrganizationId },
                        principalTable: "loan_applications",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "loan_application_restructuring_assessments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RestructuringRequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    AssessmentNotes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loan_application_restructuring_assessments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_loan_application_restructuring_assessments_loan_application~",
                        columns: x => new { x.RestructuringRequestId, x.OrganizationId },
                        principalTable: "loan_application_restructuring_requests",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_restructuring_assessments_OrganizationId_A~",
                table: "loan_application_restructuring_assessments",
                columns: new[] { "OrganizationId", "AssessedByUserId", "AssessedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_restructuring_assessments_RestructuringReq~",
                table: "loan_application_restructuring_assessments",
                columns: new[] { "RestructuringRequestId", "OrganizationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_restructuring_requests_LoanApplicationId_O~",
                table: "loan_application_restructuring_requests",
                columns: new[] { "LoanApplicationId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_restructuring_requests_OrganizationId_Loa~1",
                table: "loan_application_restructuring_requests",
                columns: new[] { "OrganizationId", "LoanApplicationId", "RequestedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_restructuring_requests_OrganizationId_Loan~",
                table: "loan_application_restructuring_requests",
                columns: new[] { "OrganizationId", "LoanApplicationId", "IdempotencyKey" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "loan_application_restructuring_assessments");

            migrationBuilder.DropTable(
                name: "loan_application_restructuring_requests");
        }
    }
}
