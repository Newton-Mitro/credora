using System.ComponentModel.DataAnnotations;
using Credora.Domain.Loans;

namespace Credora.Api.Contracts;

public sealed record LoanApplicationRepaymentEntryRequest(
    Guid InstallmentId,
    Guid IdempotencyKey,
    decimal Amount,
    DateOnly PaymentDate,
    [param: Required, StringLength(1000, MinimumLength = 1)] string Notes,
    LoanRepaymentChannel Channel = LoanRepaymentChannel.BankTransfer,
    Guid? FundingAccountId = null,
    Guid? TellerSessionId = null,
    string? BankTransferReference = null);
