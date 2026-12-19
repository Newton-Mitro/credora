using Credora.Domain.Common;

namespace Credora.Domain.Loans;

public sealed class LoanAccountLifecycleAction : OrganizationScopedEntity
{
    public Guid LoanApplicationId { get; set; }
    public Guid LoanAccountId { get; set; }
    public Guid IdempotencyKey { get; set; }
    public LoanAccountLifecycleActionType Type { get; set; }
    public decimal Amount { get; set; }
    public DateOnly EffectiveDate { get; set; }
    public Guid? FundingAccountId { get; set; }
    public LoanAccountLifecycleActionStatus Status { get; set; } =
        LoanAccountLifecycleActionStatus.Pending;
    public string Notes { get; set; } = string.Empty;
    public Guid RequestedByUserId { get; set; }
    public DateTimeOffset RequestedAt { get; set; }
    public Guid? ApprovedByUserId { get; set; }
    public DateTimeOffset? ApprovedAt { get; set; }
    public string? ApprovalNotes { get; set; }
    public Guid? RejectedByUserId { get; set; }
    public DateTimeOffset? RejectedAt { get; set; }
    public string? RejectionReason { get; set; }
    public decimal WaivedAmount { get; set; }
    public Guid? JournalPostingId { get; set; }
}

public enum LoanAccountLifecycleActionType
{
    Recovery,
    Payoff,
    Settlement,
    WriteOff
}

public enum LoanAccountLifecycleActionStatus
{
    Pending,
    Approved,
    Rejected
}
