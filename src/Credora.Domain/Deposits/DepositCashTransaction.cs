using Credora.Domain.Accounting;
using Credora.Domain.Common;
using Credora.Domain.Organizations;

namespace Credora.Domain.Deposits;

public sealed class DepositCashTransaction : OrganizationScopedEntity
{
    public Guid DepositAccountId { get; set; }
    public Guid TellerSessionId { get; set; }
    public Guid CashAccountId { get; set; }
    public Guid DepositLiabilityAccountId { get; set; }
    public Guid IdempotencyKey { get; set; }
    public decimal Amount { get; set; }
    public DepositCashTransactionType Type { get; set; }
    public DepositCashTransactionStatus Status { get; set; } = DepositCashTransactionStatus.PendingApproval;
    public string Reference { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public DateTimeOffset RecordedAt { get; set; }
    public Guid RecordedById { get; set; }
    public DateTimeOffset? ResolvedAt { get; set; }
    public Guid? ResolvedById { get; set; }
    public string? RejectionReason { get; set; }
    public Guid? JournalPostingId { get; set; }
    public int Revision { get; set; }
    public DepositAccount? DepositAccount { get; set; }
    public TellerSession? TellerSession { get; set; }
    public JournalPosting? JournalPosting { get; set; }

    public void Approve(Guid approverUserId, DateTimeOffset resolvedAt, Guid journalPostingId)
    {
        if (Status != DepositCashTransactionStatus.PendingApproval)
        {
            throw new InvalidOperationException("Only a pending deposit transaction can be approved.");
        }
        if (approverUserId == Guid.Empty || approverUserId == RecordedById)
        {
            throw new InvalidOperationException("A different staff member must approve the transaction.");
        }
        if (journalPostingId == Guid.Empty)
        {
            throw new InvalidOperationException("A journal posting is required to approve the transaction.");
        }

        Status = DepositCashTransactionStatus.Posted;
        ResolvedAt = resolvedAt;
        ResolvedById = approverUserId;
        JournalPostingId = journalPostingId;
        Revision++;
    }

    public void Reject(Guid approverUserId, DateTimeOffset resolvedAt, string reason)
    {
        if (Status != DepositCashTransactionStatus.PendingApproval)
        {
            throw new InvalidOperationException("Only a pending deposit transaction can be rejected.");
        }
        if (approverUserId == Guid.Empty || approverUserId == RecordedById)
        {
            throw new InvalidOperationException("A different staff member must reject the transaction.");
        }
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 500)
        {
            throw new InvalidOperationException("A rejection reason is required and cannot exceed 500 characters.");
        }

        Status = DepositCashTransactionStatus.Rejected;
        ResolvedAt = resolvedAt;
        ResolvedById = approverUserId;
        RejectionReason = reason.Trim();
        Revision++;
    }
}

public enum DepositCashTransactionType
{
    Deposit,
    Withdrawal
}

public enum DepositCashTransactionStatus
{
    PendingApproval,
    Posted,
    Rejected
}
