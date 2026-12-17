using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddLoanInterestAccrualPermission : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                INSERT INTO "organization_role_permissions" ("OrganizationId", "RoleId", "PermissionCode")
                SELECT role."OrganizationId", role."Id", grants."PermissionCode"
                FROM "organization_roles" AS role
                INNER JOIN (
                    VALUES
                        ('LOAN_OFFICER', 'loan-applications.accrue-interest')
                ) AS grants("RoleCode", "PermissionCode")
                    ON role."Code" = grants."RoleCode"
                ON CONFLICT ("OrganizationId", "RoleId", "PermissionCode") DO NOTHING;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                DELETE FROM "organization_role_permissions" AS role_permission
                USING "organization_roles" AS role
                WHERE role_permission."OrganizationId" = role."OrganizationId"
                    AND role_permission."RoleId" = role."Id"
                    AND role."Code" = 'LOAN_OFFICER'
                    AND role_permission."PermissionCode" = 'loan-applications.accrue-interest';
                """);
        }
    }
}
