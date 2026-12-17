using System.ComponentModel.DataAnnotations;

namespace Credora.Api.Contracts;

public sealed record CreateBranchRequest(
    [param: Required, StringLength(30, MinimumLength = 2)] string Code,
    [param: Required, StringLength(200, MinimumLength = 2)] string Name,
    [param: StringLength(300)] string? Address,
    [param: StringLength(50)] string? Phone,
    Guid? CashAccountId = null);

public sealed record UpdateBranchRequest(
    [param: Required, StringLength(30, MinimumLength = 2)] string Code,
    [param: Required, StringLength(200, MinimumLength = 2)] string Name,
    [param: StringLength(300)] string? Address,
    [param: StringLength(50)] string? Phone,
    bool IsActive);

public sealed record SetBranchCashAccountRequest(Guid? CashAccountId);
