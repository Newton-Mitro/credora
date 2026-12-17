using Credora.Domain.Loans;

namespace Credora.Api.Contracts;

public sealed record LoanApplicationDisbursementRequestResponse(
    Guid Id,
    Guid IdempotencyKey,
    decimal Amount,
    string CurrencyCode,
    LoanDisbursementChannel Channel,
    Guid LoanReceivableAccountId,
    Guid FundingAccountId,
    Guid? TellerSessionId,
    string? BankTransferReference,
    DateOnly? BankTransferDate,
    string Notes,
    Guid RequestedByUserId,
    DateTimeOffset RequestedAt,
    LoanDisbursementRequestStatus Status,
    DateTimeOffset? ResolvedAt,
    Guid? ResolvedByUserId,
    string? RejectionReason,
    Guid? JournalPostingId);
