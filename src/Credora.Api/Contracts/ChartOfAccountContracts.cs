using Credora.Domain.Accounting;

namespace Credora.Api.Contracts;

public sealed record CreateChartOfAccountRequest(
    string Code,
    string Name,
    ChartAccountType AccountType,
    NormalBalance NormalBalance,
    Guid? ParentAccountId,
    bool AllowDirectPosting);

public sealed record UpdateChartOfAccountRequest(
    string Name,
    ChartAccountType AccountType,
    NormalBalance NormalBalance,
    Guid? ParentAccountId,
    bool AllowDirectPosting,
    bool IsActive);

public sealed record ChartOfAccountResponse(
    Guid Id,
    string Code,
    string Name,
    ChartAccountType AccountType,
    NormalBalance NormalBalance,
    Guid? ParentAccountId,
    string? ParentAccountName,
    bool AllowDirectPosting,
    bool IsActive);
