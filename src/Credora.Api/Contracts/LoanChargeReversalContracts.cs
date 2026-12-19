using System.ComponentModel.DataAnnotations;
using Credora.Domain.Loans;

namespace Credora.Api.Contracts;

public sealed record LoanChargeReversalRequest(
    Guid RepaymentInstallmentId,
    Guid IdempotencyKey,
    DateOnly ReversalDate,
    [param: Required, StringLength(1000, MinimumLength = 1)] string Reason);

public sealed record LoanChargeReversalApprovalRequest(
    [param: Required, StringLength(1000, MinimumLength = 1)] string ApprovalNotes);

public sealed record LoanChargeReversalResponse(
    Guid Id,
    Guid RepaymentInstallmentId,
    Guid IdempotencyKey,
    decimal Amount,
    DateOnly ReversalDate,
    string Reason,
    LoanChargeReversalStatus Status,
    Guid RequestedByUserId,
    DateTimeOffset RequestedAt,
    Guid? ApprovedByUserId,
    DateTimeOffset? ApprovedAt,
    string? ApprovalNotes,
    Guid? JournalPostingId);
