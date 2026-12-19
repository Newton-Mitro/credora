using Credora.Domain.Accounting;

namespace Credora.Api.Accounting;

public sealed record DefaultChartOfAccount(
    string Code,
    string Name,
    ChartAccountType AccountType,
    NormalBalance NormalBalance,
    string? ParentCode,
    bool AllowDirectPosting);

public static class DefaultChartOfAccountsCatalog
{
    public static IReadOnlyList<DefaultChartOfAccount> All { get; } =
    [
        new("1000", "Assets", ChartAccountType.Asset, NormalBalance.Debit, null, false),
        new("1100", "Cash and cash equivalents", ChartAccountType.Asset, NormalBalance.Debit, "1000", false),
        new("1110", "Cash on hand", ChartAccountType.Asset, NormalBalance.Debit, "1100", true),
        new("1120", "Bank accounts", ChartAccountType.Asset, NormalBalance.Debit, "1100", true),
        new("1200", "Loans receivable", ChartAccountType.Asset, NormalBalance.Debit, "1000", false),
        new("1210", "Member loans receivable", ChartAccountType.Asset, NormalBalance.Debit, "1200", true),
        new("1220", "Allowance for loan losses", ChartAccountType.Asset, NormalBalance.Credit, "1200", true),
        new("1300", "Investments", ChartAccountType.Asset, NormalBalance.Debit, "1000", true),
        new("1500", "Inventory", ChartAccountType.Asset, NormalBalance.Debit, "1000", false),
        new("1510", "Inventory stock", ChartAccountType.Asset, NormalBalance.Debit, "1500", true),
        new("1400", "Property and equipment", ChartAccountType.Asset, NormalBalance.Debit, "1000", false),
        new("1410", "Property and equipment cost", ChartAccountType.Asset, NormalBalance.Debit, "1400", true),
        new("1420", "Accumulated depreciation", ChartAccountType.Asset, NormalBalance.Credit, "1400", true),
        new("2000", "Liabilities", ChartAccountType.Liability, NormalBalance.Credit, null, false),
        new("2100", "Member deposits", ChartAccountType.Liability, NormalBalance.Credit, "2000", false),
        new("2110", "Member savings deposits", ChartAccountType.Liability, NormalBalance.Credit, "2100", true),
        new("2120", "Member term deposits", ChartAccountType.Liability, NormalBalance.Credit, "2100", true),
        new("2200", "Accounts payable", ChartAccountType.Liability, NormalBalance.Credit, "2000", true),
        new("2300", "Accrued expenses", ChartAccountType.Liability, NormalBalance.Credit, "2000", true),
        new("2400", "Taxes payable", ChartAccountType.Liability, NormalBalance.Credit, "2000", true),
        new("3000", "Member equity", ChartAccountType.Equity, NormalBalance.Credit, null, false),
        new("3100", "Member share capital", ChartAccountType.Equity, NormalBalance.Credit, "3000", true),
        new("3200", "Statutory reserves", ChartAccountType.Equity, NormalBalance.Credit, "3000", true),
        new("3300", "Retained earnings", ChartAccountType.Equity, NormalBalance.Credit, "3000", true),
        new("4000", "Operating income", ChartAccountType.Income, NormalBalance.Credit, null, false),
        new("4100", "Interest income on member loans", ChartAccountType.Income, NormalBalance.Credit, "4000", true),
        new("4200", "Fees and service charges", ChartAccountType.Income, NormalBalance.Credit, "4000", true),
        new("4300", "Investment income", ChartAccountType.Income, NormalBalance.Credit, "4000", true),
        new("4400", "Other operating income", ChartAccountType.Income, NormalBalance.Credit, "4000", true),
        new("5000", "Operating expenses", ChartAccountType.Expense, NormalBalance.Debit, null, false),
        new("5100", "Interest expense on member deposits", ChartAccountType.Expense, NormalBalance.Debit, "5000", true),
        new("5200", "Staff costs", ChartAccountType.Expense, NormalBalance.Debit, "5000", true),
        new("5300", "Administrative and operating expenses", ChartAccountType.Expense, NormalBalance.Debit, "5000", true),
        new("5400", "Loan loss provision expense", ChartAccountType.Expense, NormalBalance.Debit, "5000", true),
        new("5500", "Depreciation expense", ChartAccountType.Expense, NormalBalance.Debit, "5000", true),
        new("5600", "Other operating expenses", ChartAccountType.Expense, NormalBalance.Debit, "5000", true),
        new("5700", "Inventory consumption expense", ChartAccountType.Expense, NormalBalance.Debit, "5000", true)
    ];

    public static List<ChartOfAccount> CreateForOrganization(Guid organizationId)
    {
        var accountIds = All.ToDictionary(
            account => account.Code,
            _ => Guid.NewGuid(),
            StringComparer.Ordinal);

        return All.Select(account => new ChartOfAccount
        {
            Id = accountIds[account.Code],
            OrganizationId = organizationId,
            Code = account.Code,
            Name = account.Name,
            AccountType = account.AccountType,
            NormalBalance = account.NormalBalance,
            ParentAccountId = account.ParentCode is null ? null : accountIds[account.ParentCode],
            AllowDirectPosting = account.AllowDirectPosting
        }).ToList();
    }
}
