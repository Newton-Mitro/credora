using Credora.Domain.Loans;

namespace Credora.Api.Contracts;

public sealed record LoanAccountLifecycleActionRequest(
    LoanAccountLifecycleActionType Type,
    decimal Amount,
    DateOnly EffectiveDate,
    Guid? FundingAccountId,
    Guid IdempotencyKey,
    string Notes);

public sealed record LoanAccountLifecycleActionApprovalRequest(
    string ApprovalNotes);

public sealed record LoanAccountLifecycleActionResponse(
    Guid Id,
    LoanAccountLifecycleActionType Type,
    decimal Amount,
    DateOnly EffectiveDate,
    Guid? FundingAccountId,
    LoanAccountLifecycleActionStatus Status,
    string Notes,
    Guid RequestedByUserId,
    DateTimeOffset RequestedAt,
    Guid? ApprovedByUserId,
    DateTimeOffset? ApprovedAt,
    string? ApprovalNotes,
    Guid? JournalPostingId);
