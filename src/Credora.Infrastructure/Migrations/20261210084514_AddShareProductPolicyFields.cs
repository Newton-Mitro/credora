using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddShareProductPolicyFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DividendMethod",
                table: "share_products",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "DividendRatePercent",
                table: "share_products",
                type: "numeric(7,4)",
                precision: 7,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "MaximumSubscriptionUnits",
                table: "share_products",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MinimumHoldingPeriodDays",
                table: "share_products",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "MinimumSubscriptionUnits",
                table: "share_products",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "RedemptionAllowed",
                table: "share_products",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "TransferAllowed",
                table: "share_products",
                type: "boolean",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DividendMethod",
                table: "share_products");

            migrationBuilder.DropColumn(
                name: "DividendRatePercent",
                table: "share_products");

            migrationBuilder.DropColumn(
                name: "MaximumSubscriptionUnits",
                table: "share_products");

            migrationBuilder.DropColumn(
                name: "MinimumHoldingPeriodDays",
                table: "share_products");

            migrationBuilder.DropColumn(
                name: "MinimumSubscriptionUnits",
                table: "share_products");

            migrationBuilder.DropColumn(
                name: "RedemptionAllowed",
                table: "share_products");

            migrationBuilder.DropColumn(
                name: "TransferAllowed",
                table: "share_products");
        }
    }
}
