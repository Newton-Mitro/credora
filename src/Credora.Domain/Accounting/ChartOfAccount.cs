using Credora.Domain.Common;

namespace Credora.Domain.Accounting;

public sealed class ChartOfAccount : OrganizationScopedEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public ChartAccountType AccountType { get; set; }
    public NormalBalance NormalBalance { get; set; }
    public Guid? ParentAccountId { get; set; }
    public bool AllowDirectPosting { get; set; }
    public bool IsActive { get; set; } = true;
}

public enum ChartAccountType
{
    Asset,
    Liability,
    Equity,
    Income,
    Expense
}

public enum NormalBalance
{
    Debit,
    Credit
}
