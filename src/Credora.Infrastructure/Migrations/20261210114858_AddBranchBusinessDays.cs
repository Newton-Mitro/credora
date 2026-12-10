using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddBranchBusinessDays : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_branches_Id_OrganizationId",
                table: "branches",
                columns: new[] { "Id", "OrganizationId" });

            migrationBuilder.CreateTable(
                name: "branch_business_days",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: false),
                    BusinessDate = table.Column<DateOnly>(type: "date", nullable: false),
                    OpenedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    OpenedById = table.Column<Guid>(type: "uuid", nullable: true),
                    ClosedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ClosedById = table.Column<Guid>(type: "uuid", nullable: true),
                    IsClosed = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_branch_business_days", x => x.Id);
                    table.UniqueConstraint("AK_branch_business_days_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_branch_business_days_branches_BranchId_OrganizationId",
                        columns: x => new { x.BranchId, x.OrganizationId },
                        principalTable: "branches",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_branch_business_days_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_branch_business_days_BranchId_OrganizationId",
                table: "branch_business_days",
                columns: new[] { "BranchId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_branch_business_days_OrganizationId_BranchId",
                table: "branch_business_days",
                columns: new[] { "OrganizationId", "BranchId" },
                unique: true,
                filter: "\"IsClosed\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_branch_business_days_OrganizationId_BranchId_BusinessDate",
                table: "branch_business_days",
                columns: new[] { "OrganizationId", "BranchId", "BusinessDate" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "branch_business_days");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_branches_Id_OrganizationId",
                table: "branches");
        }
    }
}
