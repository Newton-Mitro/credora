using System.ComponentModel.DataAnnotations;
using Credora.Domain.Loans;

namespace Credora.Api.Contracts;

public sealed record LoanApplicationApprovalRequest(
    [param: Required, EnumDataType(typeof(LoanApprovalDecision))] LoanApprovalDecision? Decision,
    [param: Required, StringLength(1000, MinimumLength = 1)] string Notes);
