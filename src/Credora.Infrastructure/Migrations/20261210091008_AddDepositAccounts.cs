using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDepositAccounts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "deposit_accounts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    DepositProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    DepositProductPolicyVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountReference = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CurrencyCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    OpeningBalance = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_deposit_accounts", x => x.Id);
                    table.UniqueConstraint("AK_deposit_accounts_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.UniqueConstraint("AK_deposit_accounts_Id_OrganizationId_DepositProductId", x => new { x.Id, x.OrganizationId, x.DepositProductId });
                    table.ForeignKey(
                        name: "FK_deposit_accounts_customers_CustomerId_OrganizationId",
                        columns: x => new { x.CustomerId, x.OrganizationId },
                        principalTable: "customers",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_deposit_accounts_deposit_product_policy_versions_DepositPro~",
                        columns: x => new { x.DepositProductPolicyVersionId, x.OrganizationId, x.DepositProductId },
                        principalTable: "deposit_product_policy_versions",
                        principalColumns: new[] { "Id", "OrganizationId", "DepositProductId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_deposit_accounts_deposit_products_DepositProductId_Organiza~",
                        columns: x => new { x.DepositProductId, x.OrganizationId },
                        principalTable: "deposit_products",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "deposit_account_opening_decisions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DepositAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    Decision = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ApproverUserId = table.Column<Guid>(type: "uuid", nullable: false),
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
                    table.PrimaryKey("PK_deposit_account_opening_decisions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_deposit_account_opening_decisions_AspNetUsers_ApproverUserId",
                        column: x => x.ApproverUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_deposit_account_opening_decisions_deposit_accounts_DepositA~",
                        columns: x => new { x.DepositAccountId, x.OrganizationId },
                        principalTable: "deposit_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_deposit_account_opening_decisions_ApproverUserId",
                table: "deposit_account_opening_decisions",
                column: "ApproverUserId");

            migrationBuilder.CreateIndex(
                name: "UX_deposit_account_opening_decision",
                table: "deposit_account_opening_decisions",
                columns: new[] { "DepositAccountId", "OrganizationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_deposit_accounts_CustomerId_OrganizationId",
                table: "deposit_accounts",
                columns: new[] { "CustomerId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_deposit_accounts_DepositProductId_OrganizationId",
                table: "deposit_accounts",
                columns: new[] { "DepositProductId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_deposit_accounts_DepositProductPolicyVersionId_Organization~",
                table: "deposit_accounts",
                columns: new[] { "DepositProductPolicyVersionId", "OrganizationId", "DepositProductId" });

            migrationBuilder.CreateIndex(
                name: "IX_deposit_accounts_OrganizationId_AccountReference",
                table: "deposit_accounts",
                columns: new[] { "OrganizationId", "AccountReference" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_deposit_accounts_OrganizationId_CustomerId_CreatedAt",
                table: "deposit_accounts",
                columns: new[] { "OrganizationId", "CustomerId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_deposit_accounts_OrganizationId_Status_CreatedAt",
                table: "deposit_accounts",
                columns: new[] { "OrganizationId", "Status", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "deposit_account_opening_decisions");

            migrationBuilder.DropTable(
                name: "deposit_accounts");
        }
    }
}
