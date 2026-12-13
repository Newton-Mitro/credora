using Credora.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations;

[DbContext(typeof(CredoraDbContext))]
[Migration("20261213055200_SeedDefaultChartOfAccounts")]
public sealed class SeedDefaultChartOfAccounts : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            WITH templates(code, name, account_type, normal_balance, parent_code, allow_direct_posting) AS (
                VALUES
                    ('1000', 'Assets', 'Asset', 'Debit', NULL::text, FALSE),
                    ('1100', 'Cash and cash equivalents', 'Asset', 'Debit', '1000', FALSE),
                    ('1110', 'Cash on hand', 'Asset', 'Debit', '1100', TRUE),
                    ('1120', 'Bank accounts', 'Asset', 'Debit', '1100', TRUE),
                    ('1200', 'Loans receivable', 'Asset', 'Debit', '1000', FALSE),
                    ('1210', 'Member loans receivable', 'Asset', 'Debit', '1200', TRUE),
                    ('1220', 'Allowance for loan losses', 'Asset', 'Credit', '1200', TRUE),
                    ('1300', 'Investments', 'Asset', 'Debit', '1000', TRUE),
                    ('1400', 'Property and equipment', 'Asset', 'Debit', '1000', FALSE),
                    ('1410', 'Property and equipment cost', 'Asset', 'Debit', '1400', TRUE),
                    ('1420', 'Accumulated depreciation', 'Asset', 'Credit', '1400', TRUE),
                    ('2000', 'Liabilities', 'Liability', 'Credit', NULL::text, FALSE),
                    ('2100', 'Member deposits', 'Liability', 'Credit', '2000', FALSE),
                    ('2110', 'Member savings deposits', 'Liability', 'Credit', '2100', TRUE),
                    ('2120', 'Member term deposits', 'Liability', 'Credit', '2100', TRUE),
                    ('2200', 'Accounts payable', 'Liability', 'Credit', '2000', TRUE),
                    ('2300', 'Accrued expenses', 'Liability', 'Credit', '2000', TRUE),
                    ('2400', 'Taxes payable', 'Liability', 'Credit', '2000', TRUE),
                    ('3000', 'Member equity', 'Equity', 'Credit', NULL::text, FALSE),
                    ('3100', 'Member share capital', 'Equity', 'Credit', '3000', TRUE),
                    ('3200', 'Statutory reserves', 'Equity', 'Credit', '3000', TRUE),
                    ('3300', 'Retained earnings', 'Equity', 'Credit', '3000', TRUE),
                    ('4000', 'Operating income', 'Income', 'Credit', NULL::text, FALSE),
                    ('4100', 'Interest income on member loans', 'Income', 'Credit', '4000', TRUE),
                    ('4200', 'Fees and service charges', 'Income', 'Credit', '4000', TRUE),
                    ('4300', 'Investment income', 'Income', 'Credit', '4000', TRUE),
                    ('4400', 'Other operating income', 'Income', 'Credit', '4000', TRUE),
                    ('5000', 'Operating expenses', 'Expense', 'Debit', NULL::text, FALSE),
                    ('5100', 'Interest expense on member deposits', 'Expense', 'Debit', '5000', TRUE),
                    ('5200', 'Staff costs', 'Expense', 'Debit', '5000', TRUE),
                    ('5300', 'Administrative and operating expenses', 'Expense', 'Debit', '5000', TRUE),
                    ('5400', 'Loan loss provision expense', 'Expense', 'Debit', '5000', TRUE),
                    ('5500', 'Depreciation expense', 'Expense', 'Debit', '5000', TRUE),
                    ('5600', 'Other operating expenses', 'Expense', 'Debit', '5000', TRUE)
            ),
            organizations_without_accounts AS MATERIALIZED (
                SELECT organization."Id"
                FROM organizations AS organization
                WHERE NOT EXISTS (
                    SELECT 1
                    FROM chart_of_accounts AS account
                    WHERE account."OrganizationId" = organization."Id"
                )
            ),
            account_ids AS MATERIALIZED (
                SELECT
                    organization."Id" AS organization_id,
                    gen_random_uuid() AS account_id,
                    template.code,
                    template.name,
                    template.account_type,
                    template.normal_balance,
                    template.parent_code,
                    template.allow_direct_posting
                FROM organizations_without_accounts AS organization
                CROSS JOIN templates AS template
            )
            INSERT INTO chart_of_accounts (
                "Id",
                "OrganizationId",
                "Code",
                "Name",
                "AccountType",
                "NormalBalance",
                "ParentAccountId",
                "AllowDirectPosting",
                "IsActive",
                "CreatedAt"
            )
            SELECT
                account.account_id,
                account.organization_id,
                account.code,
                account.name,
                account.account_type,
                account.normal_balance,
                parent.account_id,
                account.allow_direct_posting,
                TRUE,
                now()
            FROM account_ids AS account
            LEFT JOIN account_ids AS parent
                ON parent.organization_id = account.organization_id
                AND parent.code = account.parent_code;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Seeded charts may have been used or customized after migration.
    }
}
