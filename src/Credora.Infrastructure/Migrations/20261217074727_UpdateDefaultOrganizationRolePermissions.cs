using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UpdateDefaultOrganizationRolePermissions : Migration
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
                        ('BRANCH_MANAGER', 'branches.teller-sessions.transfer'),
                        ('TELLER_CASHIER', 'payments.read'),
                        ('TELLER_CASHIER', 'payments.record'),
                        ('LOAN_OFFICER', 'loan-applications.record-repayment-schedule'),
                        ('LOAN_OFFICER', 'loan-applications.record-restructuring-request'),
                        ('READ_ONLY_AUDITOR', 'reports.export')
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
                USING "organization_roles" AS role,
                    (
                        VALUES
                            ('BRANCH_MANAGER', 'branches.teller-sessions.transfer'),
                            ('TELLER_CASHIER', 'payments.read'),
                            ('TELLER_CASHIER', 'payments.record'),
                            ('LOAN_OFFICER', 'loan-applications.record-repayment-schedule'),
                            ('LOAN_OFFICER', 'loan-applications.record-restructuring-request'),
                            ('READ_ONLY_AUDITOR', 'reports.export')
                    ) AS grants("RoleCode", "PermissionCode")
                WHERE role_permission."OrganizationId" = role."OrganizationId"
                    AND role_permission."RoleId" = role."Id"
                    AND role."Code" = grants."RoleCode"
                    AND role_permission."PermissionCode" = grants."PermissionCode";
                """);
        }
    }
}
