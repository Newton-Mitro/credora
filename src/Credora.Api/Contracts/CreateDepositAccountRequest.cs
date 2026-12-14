using System.ComponentModel.DataAnnotations;

namespace Credora.Api.Contracts;

public sealed record CreateDepositAccountRequest(
    [param: Required] Guid CustomerId,
    [param: Required] Guid DepositProductId,
    Guid? BranchId = null);
