using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddLoanProductPolicyFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "AnnualRatePercent",
                table: "loan_products",
                type: "numeric(7,4)",
                precision: 7,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "GracePeriodDays",
                table: "loan_products",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "InterestCalculationMethod",
                table: "loan_products",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "LateFeePercent",
                table: "loan_products",
                type: "numeric(7,4)",
                precision: 7,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MaximumTermMonths",
                table: "loan_products",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MinimumTermMonths",
                table: "loan_products",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ProcessingFeePercent",
                table: "loan_products",
                type: "numeric(7,4)",
                precision: 7,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RepaymentFrequency",
                table: "loan_products",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "RequiresCollateral",
                table: "loan_products",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "RequiresGuarantor",
                table: "loan_products",
                type: "boolean",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AnnualRatePercent",
                table: "loan_products");

            migrationBuilder.DropColumn(
                name: "GracePeriodDays",
                table: "loan_products");

            migrationBuilder.DropColumn(
                name: "InterestCalculationMethod",
                table: "loan_products");

            migrationBuilder.DropColumn(
                name: "LateFeePercent",
                table: "loan_products");

            migrationBuilder.DropColumn(
                name: "MaximumTermMonths",
                table: "loan_products");

            migrationBuilder.DropColumn(
                name: "MinimumTermMonths",
                table: "loan_products");

            migrationBuilder.DropColumn(
                name: "ProcessingFeePercent",
                table: "loan_products");

            migrationBuilder.DropColumn(
                name: "RepaymentFrequency",
                table: "loan_products");

            migrationBuilder.DropColumn(
                name: "RequiresCollateral",
                table: "loan_products");

            migrationBuilder.DropColumn(
                name: "RequiresGuarantor",
                table: "loan_products");
        }
    }
}
