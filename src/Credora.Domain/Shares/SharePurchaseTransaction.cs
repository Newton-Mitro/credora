using Credora.Domain.Accounting;
using Credora.Domain.Common;
using Credora.Domain.Organizations;

namespace Credora.Domain.Shares;

public sealed class SharePurchaseTransaction : OrganizationScopedEntity
{
    public Guid ShareAccountId { get; set; }
    public Guid TellerSessionId { get; set; }
    public Guid CashAccountId { get; set; }
    public Guid ShareCapitalAccountId { get; set; }
    public Guid IdempotencyKey { get; set; }
    public decimal Units { get; set; }
    public decimal UnitValue { get; set; }
    public decimal Amount { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public SharePurchaseStatus Status { get; set; } = SharePurchaseStatus.PendingApproval;
    public string Reference { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public DateTimeOffset RecordedAt { get; set; }
    public Guid RecordedById { get; set; }
    public DateTimeOffset? ResolvedAt { get; set; }
    public Guid? ResolvedById { get; set; }
    public string? RejectionReason { get; set; }
    public Guid? JournalPostingId { get; set; }
    public int Revision { get; set; }
    public ShareAccount? ShareAccount { get; set; }
    public TellerSession? TellerSession { get; set; }
    public JournalPosting? JournalPosting { get; set; }

    public void Approve(Guid approverUserId, DateTimeOffset resolvedAt, Guid journalPostingId)
    {
        if (Status != SharePurchaseStatus.PendingApproval)
        {
            throw new InvalidOperationException("Only a pending share purchase can be approved.");
        }
        if (approverUserId == Guid.Empty || approverUserId == RecordedById)
        {
            throw new InvalidOperationException("A different staff member must approve the share purchase.");
        }
        if (journalPostingId == Guid.Empty)
        {
            throw new InvalidOperationException("A journal posting is required to approve the share purchase.");
        }

        Status = SharePurchaseStatus.Posted;
        ResolvedAt = resolvedAt;
        ResolvedById = approverUserId;
        JournalPostingId = journalPostingId;
        Revision++;
    }

    public void Reject(Guid approverUserId, DateTimeOffset resolvedAt, string reason)
    {
        if (Status != SharePurchaseStatus.PendingApproval)
        {
            throw new InvalidOperationException("Only a pending share purchase can be rejected.");
        }
        if (approverUserId == Guid.Empty || approverUserId == RecordedById)
        {
            throw new InvalidOperationException("A different staff member must reject the share purchase.");
        }
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 500)
        {
            throw new InvalidOperationException("A rejection reason is required and cannot exceed 500 characters.");
        }

        Status = SharePurchaseStatus.Rejected;
        ResolvedAt = resolvedAt;
        ResolvedById = approverUserId;
        RejectionReason = reason.Trim();
        Revision++;
    }
}

public enum SharePurchaseStatus
{
    PendingApproval,
    Posted,
    Rejected
}
