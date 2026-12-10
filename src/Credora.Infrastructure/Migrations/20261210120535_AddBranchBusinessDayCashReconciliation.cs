using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddBranchBusinessDayCashReconciliation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CashVarianceCount",
                table: "branch_business_days",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CashVarianceTotal",
                table: "branch_business_days",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CountedCashTotal",
                table: "branch_business_days",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ExpectedCashTotal",
                table: "branch_business_days",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CashVarianceCount",
                table: "branch_business_days");

            migrationBuilder.DropColumn(
                name: "CashVarianceTotal",
                table: "branch_business_days");

            migrationBuilder.DropColumn(
                name: "CountedCashTotal",
                table: "branch_business_days");

            migrationBuilder.DropColumn(
                name: "ExpectedCashTotal",
                table: "branch_business_days");
        }
    }
}
