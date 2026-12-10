using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RecordLoanApplicationGuarantorsAndCollateral : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "loan_application_collateral",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerCustomerId = table.Column<Guid>(type: "uuid", nullable: true),
                    Type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loan_application_collateral", x => x.Id);
                    table.ForeignKey(
                        name: "FK_loan_application_collateral_customers_OwnerCustomerId_Organ~",
                        columns: x => new { x.OwnerCustomerId, x.OrganizationId },
                        principalTable: "customers",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_application_collateral_loan_applications_LoanApplicati~",
                        columns: x => new { x.LoanApplicationId, x.OrganizationId },
                        principalTable: "loan_applications",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "loan_application_guarantors",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    GuarantorCustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Relationship = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loan_application_guarantors", x => x.Id);
                    table.ForeignKey(
                        name: "FK_loan_application_guarantors_customers_GuarantorCustomerId_O~",
                        columns: x => new { x.GuarantorCustomerId, x.OrganizationId },
                        principalTable: "customers",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_application_guarantors_loan_applications_LoanApplicati~",
                        columns: x => new { x.LoanApplicationId, x.OrganizationId },
                        principalTable: "loan_applications",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_collateral_LoanApplicationId_OrganizationId",
                table: "loan_application_collateral",
                columns: new[] { "LoanApplicationId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_collateral_OrganizationId_LoanApplicationI~",
                table: "loan_application_collateral",
                columns: new[] { "OrganizationId", "LoanApplicationId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_collateral_OwnerCustomerId_OrganizationId",
                table: "loan_application_collateral",
                columns: new[] { "OwnerCustomerId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_guarantors_GuarantorCustomerId_Organizatio~",
                table: "loan_application_guarantors",
                columns: new[] { "GuarantorCustomerId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_guarantors_LoanApplicationId_OrganizationId",
                table: "loan_application_guarantors",
                columns: new[] { "LoanApplicationId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_guarantors_OrganizationId_LoanApplicationI~",
                table: "loan_application_guarantors",
                columns: new[] { "OrganizationId", "LoanApplicationId", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "loan_application_collateral");

            migrationBuilder.DropTable(
                name: "loan_application_guarantors");
        }
    }
}
