using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDepositAndSharePolicyVersions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_share_products_Id_OrganizationId",
                table: "share_products",
                columns: new[] { "Id", "OrganizationId" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_deposit_products_Id_OrganizationId",
                table: "deposit_products",
                columns: new[] { "Id", "OrganizationId" });

            migrationBuilder.CreateTable(
                name: "deposit_product_policy_versions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DepositProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    EffectiveFrom = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    EffectiveTo = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    AnnualInterestRatePercent = table.Column<decimal>(type: "numeric(7,4)", precision: 7, scale: 4, nullable: true),
                    InterestCalculationMethod = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    InterestCreditFrequency = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    MinimumBalance = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    MaximumBalance = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    MinimumTermMonths = table.Column<int>(type: "integer", nullable: true),
                    MaximumTermMonths = table.Column<int>(type: "integer", nullable: true),
                    MaturityInstruction = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    AllowEarlyWithdrawal = table.Column<bool>(type: "boolean", nullable: true),
                    EarlyWithdrawalPenaltyPercent = table.Column<decimal>(type: "numeric(7,4)", precision: 7, scale: 4, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_deposit_product_policy_versions", x => x.Id);
                    table.UniqueConstraint("AK_deposit_product_policy_versions_Id_OrganizationId_DepositPr~", x => new { x.Id, x.OrganizationId, x.DepositProductId });
                    table.ForeignKey(
                        name: "FK_deposit_product_policy_versions_deposit_products_DepositPro~",
                        columns: x => new { x.DepositProductId, x.OrganizationId },
                        principalTable: "deposit_products",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "share_product_policy_versions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ShareProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    EffectiveFrom = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    EffectiveTo = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ShareClass = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    UnitValue = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    MinimumSubscriptionUnits = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    MaximumSubscriptionUnits = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    TransferAllowed = table.Column<bool>(type: "boolean", nullable: true),
                    RedemptionAllowed = table.Column<bool>(type: "boolean", nullable: true),
                    MinimumHoldingPeriodDays = table.Column<int>(type: "integer", nullable: true),
                    DividendMethod = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    DividendRatePercent = table.Column<decimal>(type: "numeric(7,4)", precision: 7, scale: 4, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_share_product_policy_versions", x => x.Id);
                    table.UniqueConstraint("AK_share_product_policy_versions_Id_OrganizationId_ShareProduc~", x => new { x.Id, x.OrganizationId, x.ShareProductId });
                    table.ForeignKey(
                        name: "FK_share_product_policy_versions_share_products_ShareProductId~",
                        columns: x => new { x.ShareProductId, x.OrganizationId },
                        principalTable: "share_products",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_deposit_product_policy_versions_DepositProductId_Organizati~",
                table: "deposit_product_policy_versions",
                columns: new[] { "DepositProductId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_deposit_product_policy_versions_OrganizationId_DepositProd~1",
                table: "deposit_product_policy_versions",
                columns: new[] { "OrganizationId", "DepositProductId", "EffectiveFrom" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_deposit_product_policy_versions_OrganizationId_DepositProdu~",
                table: "deposit_product_policy_versions",
                columns: new[] { "OrganizationId", "DepositProductId" },
                unique: true,
                filter: "\"EffectiveTo\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_share_product_policy_versions_OrganizationId_ShareProductId",
                table: "share_product_policy_versions",
                columns: new[] { "OrganizationId", "ShareProductId" },
                unique: true,
                filter: "\"EffectiveTo\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_share_product_policy_versions_OrganizationId_ShareProductId~",
                table: "share_product_policy_versions",
                columns: new[] { "OrganizationId", "ShareProductId", "EffectiveFrom" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_share_product_policy_versions_ShareProductId_OrganizationId",
                table: "share_product_policy_versions",
                columns: new[] { "ShareProductId", "OrganizationId" });

            migrationBuilder.Sql("""
                INSERT INTO "deposit_product_policy_versions"
                    ("Id", "OrganizationId", "DepositProductId", "EffectiveFrom", "Type",
                     "AnnualInterestRatePercent", "InterestCalculationMethod", "InterestCreditFrequency",
                     "MinimumBalance", "MaximumBalance", "MinimumTermMonths", "MaximumTermMonths",
                     "MaturityInstruction", "AllowEarlyWithdrawal", "EarlyWithdrawalPenaltyPercent",
                     "CreatedAt")
                SELECT gen_random_uuid(), "OrganizationId", "Id", CURRENT_TIMESTAMP, "Type",
                    "AnnualInterestRatePercent", "InterestCalculationMethod", "InterestCreditFrequency",
                    "MinimumBalance", "MaximumBalance", "MinimumTermMonths", "MaximumTermMonths",
                    "MaturityInstruction", "AllowEarlyWithdrawal", "EarlyWithdrawalPenaltyPercent",
                    CURRENT_TIMESTAMP
                FROM "deposit_products";

                INSERT INTO "share_product_policy_versions"
                    ("Id", "OrganizationId", "ShareProductId", "EffectiveFrom", "ShareClass", "UnitValue",
                     "MinimumSubscriptionUnits", "MaximumSubscriptionUnits", "TransferAllowed",
                     "RedemptionAllowed", "MinimumHoldingPeriodDays", "DividendMethod",
                     "DividendRatePercent", "CreatedAt")
                SELECT gen_random_uuid(), "OrganizationId", "Id", CURRENT_TIMESTAMP, "ShareClass", "UnitValue",
                    "MinimumSubscriptionUnits", "MaximumSubscriptionUnits", "TransferAllowed",
                    "RedemptionAllowed", "MinimumHoldingPeriodDays", "DividendMethod",
                    "DividendRatePercent", CURRENT_TIMESTAMP
                FROM "share_products";
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "deposit_product_policy_versions");

            migrationBuilder.DropTable(
                name: "share_product_policy_versions");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_share_products_Id_OrganizationId",
                table: "share_products");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_deposit_products_Id_OrganizationId",
                table: "deposit_products");
        }
    }
}
