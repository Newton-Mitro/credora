using System.ComponentModel.DataAnnotations;
using Credora.Domain.Loans;

namespace Credora.Api.Contracts;

public sealed record LoanApplicationRepaymentReversalRequest(
    Guid RepaymentEntryId,
    Guid IdempotencyKey,
    DateOnly ReversalDate,
    [param: Required, StringLength(1000, MinimumLength = 1)] string Reason);

public sealed record LoanApplicationRepaymentReversalApprovalRequest(
    [param: Required, StringLength(1000, MinimumLength = 1)] string ApprovalNotes);

public sealed record LoanApplicationRepaymentReversalResponse(
    Guid Id,
    Guid RepaymentEntryId,
    Guid IdempotencyKey,
    decimal Amount,
    DateOnly ReversalDate,
    string Reason,
    LoanApplicationRepaymentReversalStatus Status,
    Guid RequestedByUserId,
    DateTimeOffset RequestedAt,
    Guid? ApprovedByUserId,
    DateTimeOffset? ApprovedAt,
    string? ApprovalNotes,
    Guid? JournalPostingId);
