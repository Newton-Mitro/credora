using Credora.Domain.Accounting;

namespace Credora.Api.Contracts;

public sealed record JournalVoucherLineRequest(
    Guid ChartOfAccountId,
    JournalEntrySide Side,
    string Amount,
    string? Description);

public sealed record CreateJournalVoucherRequest(
    DateOnly TransactionDate,
    string Description,
    string? Reference,
    IReadOnlyList<JournalVoucherLineRequest> Lines,
    Guid? BranchId = null);

public sealed record UpdateJournalVoucherRequest(
    DateOnly TransactionDate,
    string Description,
    string? Reference,
    IReadOnlyList<JournalVoucherLineRequest> Lines,
    Guid? BranchId = null);

public sealed record PostJournalVoucherRequest(
    DateOnly PostingDate,
    Guid IdempotencyKey,
    Guid? BranchId = null);

public sealed record CreateJournalVoucherReversalRequest(
    DateOnly TransactionDate,
    string Reason);

public sealed record JournalVoucherLineResponse(
    Guid Id,
    Guid ChartOfAccountId,
    string AccountCode,
    string AccountName,
    JournalEntrySide Side,
    string Amount,
    string? Description);

public sealed record JournalVoucherResponse(
    Guid Id,
    DateOnly TransactionDate,
    string Description,
    string? Reference,
    string CurrencyCode,
    JournalVoucherStatus Status,
    DateOnly? PostingDate,
    DateTimeOffset? PostedAt,
    Guid? PostedById,
    Guid? ReversalOfVoucherId,
    string? ReversalReason,
    Guid? ReversalVoucherId,
    JournalVoucherStatus? ReversalVoucherStatus,
    string TotalDebits,
    string TotalCredits,
    IReadOnlyList<JournalVoucherLineResponse> Lines,
    Guid? BranchId = null);
