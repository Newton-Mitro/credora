using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddLoanProductPolicyVersions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "LoanProductPolicyVersionId",
                table: "loan_applications",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "loan_product_policy_versions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    EffectiveFrom = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    EffectiveTo = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    AnnualRatePercent = table.Column<decimal>(type: "numeric(7,4)", precision: 7, scale: 4, nullable: true),
                    InterestCalculationMethod = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    MinimumTermMonths = table.Column<int>(type: "integer", nullable: true),
                    MaximumTermMonths = table.Column<int>(type: "integer", nullable: true),
                    RepaymentFrequency = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    GracePeriodDays = table.Column<int>(type: "integer", nullable: true),
                    ProcessingFeePercent = table.Column<decimal>(type: "numeric(7,4)", precision: 7, scale: 4, nullable: true),
                    LateFeePercent = table.Column<decimal>(type: "numeric(7,4)", precision: 7, scale: 4, nullable: true),
                    RequiresGuarantor = table.Column<bool>(type: "boolean", nullable: true),
                    RequiresCollateral = table.Column<bool>(type: "boolean", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loan_product_policy_versions", x => x.Id);
                    table.UniqueConstraint("AK_loan_product_policy_versions_Id_OrganizationId_LoanProductId", x => new { x.Id, x.OrganizationId, x.LoanProductId });
                    table.ForeignKey(
                        name: "FK_loan_product_policy_versions_loan_products_LoanProductId_Or~",
                        columns: x => new { x.LoanProductId, x.OrganizationId },
                        principalTable: "loan_products",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_loan_applications_LoanProductPolicyVersionId_OrganizationId~",
                table: "loan_applications",
                columns: new[] { "LoanProductPolicyVersionId", "OrganizationId", "LoanProductId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_product_policy_versions_LoanProductId_OrganizationId",
                table: "loan_product_policy_versions",
                columns: new[] { "LoanProductId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_product_policy_versions_OrganizationId_LoanProductId",
                table: "loan_product_policy_versions",
                columns: new[] { "OrganizationId", "LoanProductId" },
                unique: true,
                filter: "\"EffectiveTo\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_loan_product_policy_versions_OrganizationId_LoanProductId_E~",
                table: "loan_product_policy_versions",
                columns: new[] { "OrganizationId", "LoanProductId", "EffectiveFrom" },
                unique: true);

            migrationBuilder.Sql("""
                INSERT INTO "loan_product_policy_versions"
                    ("Id", "OrganizationId", "LoanProductId", "EffectiveFrom",
                     "AnnualRatePercent", "InterestCalculationMethod", "MinimumTermMonths",
                     "MaximumTermMonths", "RepaymentFrequency", "GracePeriodDays",
                     "ProcessingFeePercent", "LateFeePercent", "RequiresGuarantor",
                     "RequiresCollateral", "CreatedAt")
                SELECT gen_random_uuid(), "OrganizationId", "Id", CURRENT_TIMESTAMP,
                    "AnnualRatePercent", "InterestCalculationMethod", "MinimumTermMonths",
                    "MaximumTermMonths", "RepaymentFrequency", "GracePeriodDays",
                    "ProcessingFeePercent", "LateFeePercent", "RequiresGuarantor",
                    "RequiresCollateral", CURRENT_TIMESTAMP
                FROM "loan_products";
                """);

            migrationBuilder.AddForeignKey(
                name: "FK_loan_applications_loan_product_policy_versions_LoanProductP~",
                table: "loan_applications",
                columns: new[] { "LoanProductPolicyVersionId", "OrganizationId", "LoanProductId" },
                principalTable: "loan_product_policy_versions",
                principalColumns: new[] { "Id", "OrganizationId", "LoanProductId" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_loan_applications_loan_product_policy_versions_LoanProductP~",
                table: "loan_applications");

            migrationBuilder.DropTable(
                name: "loan_product_policy_versions");

            migrationBuilder.DropIndex(
                name: "IX_loan_applications_LoanProductPolicyVersionId_OrganizationId~",
                table: "loan_applications");

            migrationBuilder.DropColumn(
                name: "LoanProductPolicyVersionId",
                table: "loan_applications");
        }
    }
}
