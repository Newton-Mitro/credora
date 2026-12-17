using Credora.Domain.Common;

namespace Credora.Domain.Loans;

public sealed class LoanApplicationDisbursementRequest : OrganizationScopedEntity
{
    public Guid LoanApplicationId { get; set; }
    public Guid IdempotencyKey { get; set; }
    public decimal Amount { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public LoanDisbursementChannel Channel { get; set; }
    public Guid LoanReceivableAccountId { get; set; }
    public Guid FundingAccountId { get; set; }
    public Guid? TellerSessionId { get; set; }
    public string? BankTransferReference { get; set; }
    public DateOnly? BankTransferDate { get; set; }
    public string Notes { get; set; } = string.Empty;
    public Guid RequestedByUserId { get; set; }
    public DateTimeOffset RequestedAt { get; set; }
    public LoanDisbursementRequestStatus Status { get; set; } = LoanDisbursementRequestStatus.Pending;
    public DateTimeOffset? ResolvedAt { get; set; }
    public Guid? ResolvedByUserId { get; set; }
    public string? RejectionReason { get; set; }
    public Guid? JournalPostingId { get; set; }

    public void Approve(Guid approverUserId, DateTimeOffset resolvedAt, Guid journalPostingId)
    {
        if (Status != LoanDisbursementRequestStatus.Pending)
        {
            throw new InvalidOperationException("Only a pending loan disbursement can be approved.");
        }
        if (approverUserId == Guid.Empty || approverUserId == RequestedByUserId)
        {
            throw new InvalidOperationException("A different staff member must approve the loan disbursement.");
        }
        if (journalPostingId == Guid.Empty)
        {
            throw new InvalidOperationException("A journal posting is required to approve the loan disbursement.");
        }

        Status = LoanDisbursementRequestStatus.Posted;
        ResolvedAt = resolvedAt;
        ResolvedByUserId = approverUserId;
        JournalPostingId = journalPostingId;
    }

    public void Reject(Guid approverUserId, DateTimeOffset resolvedAt, string reason)
    {
        if (Status != LoanDisbursementRequestStatus.Pending)
        {
            throw new InvalidOperationException("Only a pending loan disbursement can be rejected.");
        }
        if (approverUserId == Guid.Empty || approverUserId == RequestedByUserId)
        {
            throw new InvalidOperationException("A different staff member must reject the loan disbursement.");
        }
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 500)
        {
            throw new InvalidOperationException("A rejection reason is required and cannot exceed 500 characters.");
        }

        Status = LoanDisbursementRequestStatus.Rejected;
        ResolvedAt = resolvedAt;
        ResolvedByUserId = approverUserId;
        RejectionReason = reason.Trim();
    }
}

public enum LoanDisbursementChannel
{
    TellerCash,
    BankTransfer
}

public enum LoanDisbursementRequestStatus
{
    Pending,
    Posted,
    Rejected
}
