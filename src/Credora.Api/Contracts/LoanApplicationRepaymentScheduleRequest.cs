using System.ComponentModel.DataAnnotations;

namespace Credora.Api.Contracts;

public sealed record LoanApplicationRepaymentScheduleRequest(
    [param: Required, MinLength(1)] IReadOnlyList<LoanApplicationRepaymentInstallmentRequest> Installments,
    [param: Required, StringLength(1000, MinimumLength = 1)] string Notes);

public sealed record LoanApplicationRepaymentInstallmentRequest(DateOnly DueDate, decimal PrincipalAmount);
