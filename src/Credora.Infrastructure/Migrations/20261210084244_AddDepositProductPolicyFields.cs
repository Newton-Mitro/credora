using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDepositProductPolicyFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AllowEarlyWithdrawal",
                table: "deposit_products",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "AnnualInterestRatePercent",
                table: "deposit_products",
                type: "numeric(7,4)",
                precision: 7,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "EarlyWithdrawalPenaltyPercent",
                table: "deposit_products",
                type: "numeric(7,4)",
                precision: 7,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "InterestCalculationMethod",
                table: "deposit_products",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "InterestCreditFrequency",
                table: "deposit_products",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MaturityInstruction",
                table: "deposit_products",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "MaximumBalance",
                table: "deposit_products",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MaximumTermMonths",
                table: "deposit_products",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "MinimumBalance",
                table: "deposit_products",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MinimumTermMonths",
                table: "deposit_products",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AllowEarlyWithdrawal",
                table: "deposit_products");

            migrationBuilder.DropColumn(
                name: "AnnualInterestRatePercent",
                table: "deposit_products");

            migrationBuilder.DropColumn(
                name: "EarlyWithdrawalPenaltyPercent",
                table: "deposit_products");

            migrationBuilder.DropColumn(
                name: "InterestCalculationMethod",
                table: "deposit_products");

            migrationBuilder.DropColumn(
                name: "InterestCreditFrequency",
                table: "deposit_products");

            migrationBuilder.DropColumn(
                name: "MaturityInstruction",
                table: "deposit_products");

            migrationBuilder.DropColumn(
                name: "MaximumBalance",
                table: "deposit_products");

            migrationBuilder.DropColumn(
                name: "MaximumTermMonths",
                table: "deposit_products");

            migrationBuilder.DropColumn(
                name: "MinimumBalance",
                table: "deposit_products");

            migrationBuilder.DropColumn(
                name: "MinimumTermMonths",
                table: "deposit_products");
        }
    }
}
