using System.ComponentModel.DataAnnotations;
using Credora.Domain.Loans;

namespace Credora.Api.Contracts;

public sealed record LoanApplicationDisbursementRecordRequest(
    decimal Amount,
    Guid IdempotencyKey,
    LoanDisbursementChannel Channel,
    Guid? TellerSessionId,
    Guid? FundingAccountId,
    [param: StringLength(200)] string? BankTransferReference,
    DateOnly? BankTransferDate,
    [param: Required, StringLength(1000, MinimumLength = 1)] string Notes);

public sealed record RejectLoanApplicationDisbursementRequest(
    [param: Required, StringLength(500, MinimumLength = 1)] string Reason);
