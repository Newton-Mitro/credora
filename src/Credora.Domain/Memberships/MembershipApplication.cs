using Credora.Domain.Common;
using Credora.Domain.Shares;

namespace Credora.Domain.Memberships;

public sealed class MembershipApplication : OrganizationScopedEntity
{
    public Guid CustomerId { get; set; }
    public string ApplicationNumber { get; set; } = string.Empty;
    public MembershipApplicationStatus Status { get; private set; } = MembershipApplicationStatus.Draft;
    public DateTimeOffset? SubmittedAt { get; private set; }
    public Guid? SubmittedByUserId { get; private set; }
    public Guid? ReviewedByUserId { get; private set; }
    public DateTimeOffset? ReviewedAt { get; private set; }
    public string? ReviewNotes { get; private set; }
    public Guid? FinalReviewedByUserId { get; private set; }
    public DateTimeOffset? FinalReviewedAt { get; private set; }
    public string? FinalReviewNotes { get; private set; }
    public int Revision { get; private set; }
    public ICollection<ShareSubscription> ShareSubscriptions { get; } = new List<ShareSubscription>();

    public void Submit(
        bool customerEligibleIndividual,
        bool customerKycVerified,
        bool alreadyMember,
        bool customerHasActiveSavingsAccount,
        Guid submittedByUserId,
        DateTimeOffset submittedAt)
    {
        if (Status != MembershipApplicationStatus.Draft)
        {
            throw new InvalidOperationException("Only a draft membership application can be submitted.");
        }

        if (!customerEligibleIndividual)
        {
            throw new InvalidOperationException("Only individual customers aged 18 or older may apply for membership.");
        }

        if (!customerKycVerified)
        {
            throw new InvalidOperationException("Customer KYC must be verified before membership application.");
        }

        if (alreadyMember)
        {
            throw new InvalidOperationException("The customer is already a member of this organization.");
        }
        if (!customerHasActiveSavingsAccount)
        {
            throw new InvalidOperationException("An active savings account is required before membership application.");
        }
        if (submittedByUserId == Guid.Empty)
        {
            throw new InvalidOperationException("A submitting user is required.");
        }

        Status = MembershipApplicationStatus.Submitted;
        SubmittedAt = submittedAt;
        SubmittedByUserId = submittedByUserId;
        Revision++;
    }

    public void ReviewEligibility(
        MembershipEligibilityDecision decision,
        Guid reviewerUserId,
        DateTimeOffset reviewedAt,
        string? notes)
    {
        if (Status is not (MembershipApplicationStatus.Submitted or MembershipApplicationStatus.MoreInformationRequired))
        {
            throw new InvalidOperationException("Only a submitted application awaiting eligibility review can be reviewed.");
        }
        if (!Enum.IsDefined(decision))
        {
            throw new InvalidOperationException("The membership eligibility decision is invalid.");
        }
        if (reviewerUserId == Guid.Empty)
        {
            throw new InvalidOperationException("A reviewing user is required.");
        }
        if (reviewerUserId == CreatedById || reviewerUserId == SubmittedByUserId)
        {
            throw new InvalidOperationException("The application creator or submitter cannot review the application.");
        }

        var normalizedNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        if (normalizedNotes?.Length > 1000)
        {
            throw new InvalidOperationException("Review notes cannot exceed 1000 characters.");
        }

        Status = decision switch
        {
            MembershipEligibilityDecision.Eligible => MembershipApplicationStatus.Eligible,
            MembershipEligibilityDecision.NotEligible => MembershipApplicationStatus.EligibilityRejected,
            MembershipEligibilityDecision.MoreInformationRequired => MembershipApplicationStatus.MoreInformationRequired,
            _ => throw new InvalidOperationException("The membership eligibility decision is invalid.")
        };
        ReviewedByUserId = reviewerUserId;
        ReviewedAt = reviewedAt;
        ReviewNotes = normalizedNotes;
        Revision++;
    }

    public void RecordShareSubscriptionChange()
    {
        if (Status != MembershipApplicationStatus.Eligible)
        {
            throw new InvalidOperationException("Share subscriptions can only be recorded for an eligible application.");
        }

        Revision++;
    }

    public void RecordFinalDecision(
        MembershipApplicationDecision decision,
        bool hasApprovedSubscription,
        bool hasPendingSubscription,
        Guid reviewerUserId,
        DateTimeOffset reviewedAt,
        string? notes)
    {
        if (Status != MembershipApplicationStatus.Eligible)
        {
            throw new InvalidOperationException("Only an eligible application can receive a final membership decision.");
        }
        if (!Enum.IsDefined(decision))
        {
            throw new InvalidOperationException("The final membership decision is invalid.");
        }
        if (decision == MembershipApplicationDecision.Approved && !hasApprovedSubscription)
        {
            throw new InvalidOperationException("An approved share subscription is required before final membership approval.");
        }
        if (hasPendingSubscription)
        {
            throw new InvalidOperationException("All share subscription requests must be decided before final membership approval.");
        }
        if (reviewerUserId == Guid.Empty)
        {
            throw new InvalidOperationException("A reviewing user is required.");
        }
        if (reviewerUserId == CreatedById ||
            reviewerUserId == SubmittedByUserId ||
            reviewerUserId == ReviewedByUserId)
        {
            throw new InvalidOperationException("The application creator, submitter, or eligibility reviewer cannot make the final decision.");
        }

        var normalizedNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        if (normalizedNotes?.Length > 1000)
        {
            throw new InvalidOperationException("Review notes cannot exceed 1000 characters.");
        }

        Status = decision == MembershipApplicationDecision.Approved
            ? MembershipApplicationStatus.Approved
            : MembershipApplicationStatus.Rejected;
        FinalReviewedByUserId = reviewerUserId;
        FinalReviewedAt = reviewedAt;
        FinalReviewNotes = normalizedNotes;
        Revision++;
    }
}

public enum MembershipApplicationStatus
{
    Draft,
    Submitted,
    Eligible,
    MoreInformationRequired,
    EligibilityRejected,
    Approved,
    Rejected
}

public enum MembershipApplicationDecision
{
    Approved,
    Rejected
}

public enum MembershipEligibilityDecision
{
    Eligible,
    NotEligible,
    MoreInformationRequired
}
