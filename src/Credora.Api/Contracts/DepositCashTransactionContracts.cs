using Credora.Domain.Deposits;

namespace Credora.Api.Contracts;

public sealed record CreateDepositCashTransactionRequest(
    Guid TellerSessionId,
    Guid DepositAccountId,
    DepositCashTransactionType Type,
    string Amount,
    Guid IdempotencyKey,
    string? Notes);

public sealed record RejectDepositCashTransactionRequest(string Reason);

public sealed record DepositCashTransactionResponse(
    Guid Id,
    Guid TellerSessionId,
    Guid TellerUserId,
    Guid BranchId,
    string BranchCode,
    string BranchName,
    DateOnly BusinessDate,
    Guid DepositAccountId,
    string AccountReference,
    string CustomerName,
    string ProductName,
    string CurrencyCode,
    DepositCashTransactionType Type,
    string Amount,
    DepositCashTransactionStatus Status,
    string Reference,
    string? Notes,
    DateTimeOffset RecordedAt,
    Guid RecordedById,
    DateTimeOffset? ResolvedAt,
    Guid? ResolvedById,
    string? RejectionReason,
    Guid? JournalPostingId,
    string? TellerDisplayName = null,
    string? RecordedByDisplayName = null);
