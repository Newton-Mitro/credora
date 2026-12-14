using Credora.Domain.Common;
using Credora.Domain.Customers;

namespace Credora.Domain.Deposits;

public sealed class DepositAccount : OrganizationScopedEntity
{
    public Guid? BranchId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid DepositProductId { get; set; }
    public Guid DepositProductPolicyVersionId { get; set; }
    public string AccountReference { get; set; } = string.Empty;
    public string CurrencyCode { get; set; } = string.Empty;
    public decimal OpeningBalance { get; set; }
    public DepositAccountStatus Status { get; private set; } = DepositAccountStatus.PendingApproval;
    public int Revision { get; private set; }
    public Customer Customer { get; set; } = null!;
    public DepositProduct Product { get; set; } = null!;
    public DepositProductPolicyVersion PolicyVersion { get; set; } = null!;
    public DepositAccountOpeningDecisionRecord? OpeningDecision { get; private set; }

    public DepositAccountOpeningDecisionRecord RecordOpeningDecision(
        DepositAccountDecision decision,
        Guid approverUserId,
        DateTimeOffset decidedAt,
        string? notes)
    {
        if (Status != DepositAccountStatus.PendingApproval || OpeningDecision is not null)
        {
            throw new InvalidOperationException("Only a pending deposit account can receive an opening decision.");
        }
        if (!Enum.IsDefined(decision))
        {
            throw new InvalidOperationException("The deposit account decision is invalid.");
        }
        if (approverUserId == Guid.Empty)
        {
            throw new InvalidOperationException("An approving user is required.");
        }
        if (!CreatedById.HasValue || approverUserId == CreatedById.Value)
        {
            throw new InvalidOperationException("The account opener cannot decide their own account opening.");
        }

        var normalizedNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        if (normalizedNotes is null || normalizedNotes.Length > 1000)
        {
            throw new InvalidOperationException("Decision notes are required and cannot exceed 1000 characters.");
        }

        var record = new DepositAccountOpeningDecisionRecord
        {
            OrganizationId = OrganizationId,
            DepositAccountId = Id,
            Decision = decision,
            ApproverUserId = approverUserId,
            DecidedAt = decidedAt,
            Notes = normalizedNotes
        };
        OpeningDecision = record;
        Status = decision == DepositAccountDecision.Approved
            ? DepositAccountStatus.Active
            : DepositAccountStatus.Declined;
        Revision++;
        return record;
    }
}

public enum DepositAccountStatus
{
    PendingApproval,
    Active,
    Declined
}

public enum DepositAccountDecision
{
    Approved,
    Rejected
}
