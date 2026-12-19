using Credora.Domain.Common;

namespace Credora.Domain.Loans;

public sealed class LoanChargeReversal : OrganizationScopedEntity
{
    public Guid LoanApplicationId { get; set; }
    public Guid LoanAccountId { get; set; }
    public Guid RepaymentInstallmentId { get; set; }
    public Guid IdempotencyKey { get; set; }
    public decimal Amount { get; set; }
    public DateOnly ReversalDate { get; set; }
    public string Reason { get; set; } = string.Empty;
    public LoanChargeReversalStatus Status { get; set; } =
        LoanChargeReversalStatus.Pending;
    public Guid RequestedByUserId { get; set; }
    public DateTimeOffset RequestedAt { get; set; }
    public Guid? ApprovedByUserId { get; set; }
    public DateTimeOffset? ApprovedAt { get; set; }
    public string? ApprovalNotes { get; set; }
    public Guid? JournalPostingId { get; set; }
}

public enum LoanChargeReversalStatus
{
    Pending,
    Approved,
    Rejected
}
