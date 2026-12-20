using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMultipleStaffRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "organization_user_assignment_roles",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    RoleId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organization_user_assignment_roles", x => new { x.UserId, x.OrganizationId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_organization_user_assignment_roles_organization_roles_RoleI~",
                        columns: x => new { x.RoleId, x.OrganizationId },
                        principalTable: "organization_roles",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_organization_user_assignment_roles_organization_user_assign~",
                        columns: x => new { x.UserId, x.OrganizationId },
                        principalTable: "organization_user_assignments",
                        principalColumns: new[] { "UserId", "OrganizationId" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql(
                """
                INSERT INTO organization_user_assignment_roles ("UserId", "OrganizationId", "RoleId")
                SELECT "UserId", "OrganizationId", "RoleId"
                FROM organization_user_assignments;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_organization_user_assignment_roles_RoleId_OrganizationId",
                table: "organization_user_assignment_roles",
                columns: new[] { "RoleId", "OrganizationId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "organization_user_assignment_roles");
        }
    }
}
