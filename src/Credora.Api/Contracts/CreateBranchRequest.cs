namespace Credora.Api.Contracts;

public sealed record CreateBranchRequest(
    string Code,
    string Name,
    string? Address,
    string? Phone,
    Guid? CashAccountId = null);

public sealed record SetBranchCashAccountRequest(Guid? CashAccountId);
