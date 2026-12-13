using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SeedDefaultOrganizationRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                WITH templates(code, name, permissions) AS (
                    VALUES
                        (
                            'BRANCH_MANAGER',
                            'Branch Manager',
                            ARRAY[
                                'branches.read',
                                'branches.manage',
                                'branches.business-days.read',
                                'branches.business-days.open',
                                'branches.business-days.close',
                                'branches.teller-sessions.read',
                                'branches.teller-sessions.open',
                                'branches.teller-sessions.close',
                                'reports.read'
                            ]::text[]
                        ),
                        (
                            'TELLER_CASHIER',
                            'Teller / Cashier',
                            ARRAY[
                                'branches.read',
                                'branches.business-days.read',
                                'branches.teller-sessions.read',
                                'branches.teller-sessions.open',
                                'branches.teller-sessions.close',
                                'branches.teller-cash-transactions.record',
                                'customers.read',
                                'deposit-products.read',
                                'deposit-accounts.read',
                                'deposit-accounts.open'
                            ]::text[]
                        ),
                        (
                            'LOAN_OFFICER',
                            'Loan Officer',
                            ARRAY[
                                'customers.read',
                                'customers.create',
                                'loan-products.read',
                                'loan-applications.read',
                                'loan-applications.create',
                                'loan-applications.submit',
                                'loan-applications.assess',
                                'loan-applications.security-capture'
                            ]::text[]
                        ),
                        (
                            'ACCOUNTANT',
                            'Accountant',
                            ARRAY[
                                'accounting.chart-of-accounts.read',
                                'accounting.chart-of-accounts.manage',
                                'accounting.journal-vouchers.read',
                                'accounting.journal-vouchers.manage',
                                'accounting.periods.read',
                                'accounting.periods.manage',
                                'payments.read',
                                'payments.record',
                                'payments.reconcile',
                                'reports.read',
                                'reports.export'
                            ]::text[]
                        ),
                        (
                            'HR_OFFICER',
                            'HR Officer',
                            ARRAY[
                                'hr.read',
                                'hr.manage',
                                'hr.payroll.manage'
                            ]::text[]
                        ),
                        (
                            'READ_ONLY_AUDITOR',
                            'Read-only Auditor',
                            ARRAY[
                                'branches.read',
                                'branches.business-days.read',
                                'branches.teller-sessions.read',
                                'customers.read',
                                'membership.read',
                                'members.read',
                                'share-products.read',
                                'deposit-products.read',
                                'deposit-accounts.read',
                                'loan-products.read',
                                'loan-applications.read',
                                'accounting.chart-of-accounts.read',
                                'accounting.journal-vouchers.read',
                                'accounting.periods.read',
                                'payments.read',
                                'inventory.read',
                                'hr.read',
                                'reports.read',
                                'notifications.read'
                            ]::text[]
                        )
                ),
                inserted_roles AS (
                    INSERT INTO organization_roles ("Id", "Code", "Name", "CreatedAt", "OrganizationId")
                    SELECT gen_random_uuid(), template.code, template.name, now(), organization."Id"
                    FROM organizations AS organization
                    CROSS JOIN templates AS template
                    ON CONFLICT ("OrganizationId", "Code") DO NOTHING
                    RETURNING "Id", "OrganizationId", "Code"
                )
                INSERT INTO organization_role_permissions ("OrganizationId", "RoleId", "PermissionCode")
                SELECT role."OrganizationId", role."Id", permission.permission_code
                FROM inserted_roles AS role
                JOIN templates AS template ON template.code = role."Code"
                CROSS JOIN LATERAL unnest(template.permissions) AS permission(permission_code)
                ON CONFLICT ("OrganizationId", "RoleId", "PermissionCode") DO NOTHING;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Default roles may have been assigned or customized after migration.
        }
    }
}
