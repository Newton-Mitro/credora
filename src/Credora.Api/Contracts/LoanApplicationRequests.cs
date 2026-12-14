using System.ComponentModel.DataAnnotations;

namespace Credora.Api.Contracts;

public sealed record CreateLoanApplicationRequest(
    Guid CustomerId,
    Guid LoanProductId,
    decimal RequestedAmount,
    [param: StringLength(1000)] string? Purpose,
    Guid? BranchId = null);

public sealed record UpdateLoanApplicationRequest(
    Guid CustomerId,
    Guid LoanProductId,
    decimal RequestedAmount,
    [param: StringLength(1000)] string? Purpose,
    Guid? BranchId = null);
