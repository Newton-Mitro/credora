using Credora.Domain.Memberships;

namespace Credora.Tests;

public sealed class MembershipApplicationTests
{
    [Fact]
    public void Submit_WhenCustomerIsEligible_SubmitsApplication()
    {
        var application = new MembershipApplication();
        var submitterId = Guid.NewGuid();
        var submittedAt = DateTimeOffset.UtcNow;

        application.Submit(true, true, false, true, submitterId, submittedAt);

        Assert.Equal(MembershipApplicationStatus.Submitted, application.Status);
        Assert.Equal(submittedAt, application.SubmittedAt);
        Assert.Equal(submitterId, application.SubmittedByUserId);
        Assert.Equal(1, application.Revision);
    }

    [Theory]
    [InlineData(false, true, false, true)]
    [InlineData(true, false, false, true)]
    [InlineData(true, true, true, true)]
    [InlineData(true, true, false, false)]
    public void Submit_WhenCustomerIsNotEligible_LeavesApplicationAsDraft(
        bool customerEligibleIndividual,
        bool customerKycVerified,
        bool alreadyMember,
        bool customerHasActiveSavingsAccount)
    {
        var application = new MembershipApplication();

        Assert.Throws<InvalidOperationException>(() =>
            application.Submit(
                customerEligibleIndividual,
                customerKycVerified,
                alreadyMember,
                customerHasActiveSavingsAccount,
                Guid.NewGuid(),
                DateTimeOffset.UtcNow));
        Assert.Equal(MembershipApplicationStatus.Draft, application.Status);
        Assert.Null(application.SubmittedAt);
    }

    [Fact]
    public void EligibilityReview_CanRequireInformationThenMarkEligible()
    {
        var application = SubmittedApplication();
        var firstReviewer = Guid.NewGuid();

        application.ReviewEligibility(
            MembershipEligibilityDecision.MoreInformationRequired,
            firstReviewer,
            DateTimeOffset.UtcNow,
            "Provide updated proof of address.");
        Assert.Equal(MembershipApplicationStatus.MoreInformationRequired, application.Status);

        application.ReviewEligibility(
            MembershipEligibilityDecision.Eligible,
            firstReviewer,
            DateTimeOffset.UtcNow,
            "Evidence verified.");

        Assert.Equal(MembershipApplicationStatus.Eligible, application.Status);
        Assert.Equal(firstReviewer, application.ReviewedByUserId);
        Assert.Equal(3, application.Revision);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void EligibilityReview_CreatorOrSubmitterCannotReview(bool reviewerIsSubmitter)
    {
        var creatorId = Guid.NewGuid();
        var submitterId = Guid.NewGuid();
        var application = new MembershipApplication { CreatedById = creatorId };
        application.Submit(true, true, false, true, submitterId, DateTimeOffset.UtcNow);
        var reviewerId = reviewerIsSubmitter ? submitterId : creatorId;

        Assert.Throws<InvalidOperationException>(() =>
            application.ReviewEligibility(
                MembershipEligibilityDecision.Eligible,
                reviewerId,
                DateTimeOffset.UtcNow,
                null));
        Assert.Equal(MembershipApplicationStatus.Submitted, application.Status);
    }

    [Fact]
    public void FinalApproval_AllowsEligibilityReviewerWithoutShareSubscriptionButNotApplicationMaker()
    {
        var application = EligibleApplication(out var creatorId, out var submitterId, out var eligibilityReviewerId);

        foreach (var makerId in new[] { creatorId, submitterId })
        {
            Assert.Throws<InvalidOperationException>(() =>
                application.RecordFinalDecision(
                    MembershipApplicationDecision.Approved,
                    makerId,
                    DateTimeOffset.UtcNow,
                    null));
        }

        application.RecordFinalDecision(
            MembershipApplicationDecision.Approved,
            eligibilityReviewerId,
            DateTimeOffset.UtcNow,
            "Final approval.");

        Assert.NotEqual(creatorId, eligibilityReviewerId);
        Assert.NotEqual(submitterId, eligibilityReviewerId);
        Assert.Equal(MembershipApplicationStatus.Approved, application.Status);
        Assert.Equal(eligibilityReviewerId, application.FinalReviewedByUserId);
    }

    [Fact]
    public void FinalRejection_DoesNotRequireAShareSubscription()
    {
        var application = EligibleApplication(out _, out _, out _);

        application.RecordFinalDecision(
            MembershipApplicationDecision.Rejected,
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            "Final rejection.");

        Assert.Equal(MembershipApplicationStatus.Rejected, application.Status);
    }

    private static MembershipApplication SubmittedApplication()
    {
        var application = new MembershipApplication();
        application.Submit(true, true, false, true, Guid.NewGuid(), DateTimeOffset.UtcNow);
        return application;
    }

    private static MembershipApplication EligibleApplication(
        out Guid creatorId,
        out Guid submitterId,
        out Guid eligibilityReviewerId)
    {
        creatorId = Guid.NewGuid();
        submitterId = Guid.NewGuid();
        eligibilityReviewerId = Guid.NewGuid();
        var application = new MembershipApplication { CreatedById = creatorId };
        application.Submit(true, true, false, true, submitterId, DateTimeOffset.UtcNow);
        application.ReviewEligibility(
            MembershipEligibilityDecision.Eligible,
            eligibilityReviewerId,
            DateTimeOffset.UtcNow,
            null);
        return application;
    }
}
