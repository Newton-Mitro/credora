using Credora.Domain.Loans;

namespace Credora.Api.Contracts;

public sealed record LoanApplicationDisbursementRecordResponse(
    Guid Id,
    decimal Amount,
    string CurrencyCode,
    Guid? DisbursementRequestId,
    LoanDisbursementChannel? Channel,
    Guid? LoanReceivableAccountId,
    Guid? FundingAccountId,
    Guid? TellerSessionId,
    string? BankTransferReference,
    DateOnly? TransactionDate,
    Guid RecordedByUserId,
    DateTimeOffset RecordedAt,
    Guid? ApprovedByUserId,
    DateTimeOffset? ApprovedAt,
    Guid? JournalPostingId,
    string Notes);
