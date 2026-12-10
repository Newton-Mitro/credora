using System.ComponentModel.DataAnnotations;

namespace Credora.Api.Contracts;

public sealed record LoanApplicationRepaymentEntryRequest(
    Guid InstallmentId,
    Guid IdempotencyKey,
    decimal Amount,
    DateOnly PaymentDate,
    [param: Required, StringLength(1000, MinimumLength = 1)] string Notes);
