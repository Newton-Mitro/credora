using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMembershipShareSubscriptions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "FinalReviewNotes",
                table: "membership_applications",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "FinalReviewedAt",
                table: "membership_applications",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "FinalReviewedByUserId",
                table: "membership_applications",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_membership_applications_Id_OrganizationId",
                table: "membership_applications",
                columns: new[] { "Id", "OrganizationId" });

            migrationBuilder.CreateTable(
                name: "share_subscriptions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MembershipApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ShareProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    ShareProductPolicyVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Units = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    UnitValue = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    TotalValue = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    CurrencyCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    RequestedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    DecidedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    DecidedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DecisionNotes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_share_subscriptions", x => x.Id);
                    table.UniqueConstraint("AK_share_subscriptions_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_share_subscriptions_membership_applications_MembershipAppli~",
                        columns: x => new { x.MembershipApplicationId, x.OrganizationId },
                        principalTable: "membership_applications",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_share_subscriptions_share_product_policy_versions_ShareProd~",
                        columns: x => new { x.ShareProductPolicyVersionId, x.OrganizationId, x.ShareProductId },
                        principalTable: "share_product_policy_versions",
                        principalColumns: new[] { "Id", "OrganizationId", "ShareProductId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_share_subscriptions_share_products_ShareProductId_Organizat~",
                        columns: x => new { x.ShareProductId, x.OrganizationId },
                        principalTable: "share_products",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "share_subscription_decision_records",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ShareSubscriptionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Decision = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    DecidedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    DecidedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_share_subscription_decision_records", x => x.Id);
                    table.ForeignKey(
                        name: "FK_share_subscription_decision_records_share_subscriptions_Sha~",
                        columns: x => new { x.ShareSubscriptionId, x.OrganizationId },
                        principalTable: "share_subscriptions",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_share_subscription_decision_records_ShareSubscriptionId_Org~",
                table: "share_subscription_decision_records",
                columns: new[] { "ShareSubscriptionId", "OrganizationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_share_subscriptions_MembershipApplicationId_OrganizationId",
                table: "share_subscriptions",
                columns: new[] { "MembershipApplicationId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_share_subscriptions_OrganizationId_MembershipApplicationId_~",
                table: "share_subscriptions",
                columns: new[] { "OrganizationId", "MembershipApplicationId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_share_subscriptions_ShareProductId_OrganizationId",
                table: "share_subscriptions",
                columns: new[] { "ShareProductId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_share_subscriptions_ShareProductPolicyVersionId_Organizatio~",
                table: "share_subscriptions",
                columns: new[] { "ShareProductPolicyVersionId", "OrganizationId", "ShareProductId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "share_subscription_decision_records");

            migrationBuilder.DropTable(
                name: "share_subscriptions");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_membership_applications_Id_OrganizationId",
                table: "membership_applications");

            migrationBuilder.DropColumn(
                name: "FinalReviewNotes",
                table: "membership_applications");

            migrationBuilder.DropColumn(
                name: "FinalReviewedAt",
                table: "membership_applications");

            migrationBuilder.DropColumn(
                name: "FinalReviewedByUserId",
                table: "membership_applications");
        }
    }
}
