using Credora.Domain.Loans;

namespace Credora.Tests;

public sealed class LoanApplicationTests
{
    [Fact]
    public void ReviseDraft_UpdatesRequestDetailsAndRevision()
    {
        var application = new LoanApplication();
        var customerId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        application.ReviseDraft(customerId, productId, 1200.25m, "USD", "Equipment");

        Assert.Equal(customerId, application.CustomerId);
        Assert.Equal(productId, application.LoanProductId);
        Assert.Equal(1200.25m, application.RequestedAmount);
        Assert.Equal("USD", application.CurrencyCode);
        Assert.Equal("Equipment", application.Purpose);
        Assert.Equal(1, application.Revision);
    }

    [Fact]
    public void ReviseDraft_RetainsSelectedPolicyVersion()
    {
        var application = new LoanApplication();
        var policyVersionId = Guid.NewGuid();

        application.ReviseDraft(Guid.NewGuid(), Guid.NewGuid(), 100m, "USD", null, policyVersionId);

        Assert.Equal(policyVersionId, application.LoanProductPolicyVersionId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(1.23456)]
    public void ReviseDraft_RejectsInvalidRequestedAmount(decimal amount)
    {
        var application = new LoanApplication();

        Assert.Throws<InvalidOperationException>(() =>
            application.ReviseDraft(Guid.NewGuid(), Guid.NewGuid(), amount, "USD", null));
        Assert.Equal(LoanApplicationStatus.Draft, application.Status);
        Assert.Equal(0, application.Revision);
    }

    [Fact]
    public void Submit_RecordsSubmitterAndPreventsRepeatSubmission()
    {
        var application = new LoanApplication();
        var submitterId = Guid.NewGuid();
        var submittedAt = DateTimeOffset.UtcNow;

        application.Submit(submitterId, submittedAt);

        Assert.Equal(LoanApplicationStatus.Submitted, application.Status);
        Assert.Equal(submitterId, application.SubmittedByUserId);
        Assert.Equal(submittedAt, application.SubmittedAt);
        Assert.Equal(1, application.Revision);
        Assert.Throws<InvalidOperationException>(() => application.Submit(Guid.NewGuid(), DateTimeOffset.UtcNow));
        Assert.Equal(1, application.Revision);
    }

    [Fact]
    public void ReviseDraft_CannotChangeSubmittedApplication()
    {
        var application = new LoanApplication();
        application.Submit(Guid.NewGuid(), DateTimeOffset.UtcNow);

        Assert.Throws<InvalidOperationException>(() =>
            application.ReviseDraft(Guid.NewGuid(), Guid.NewGuid(), 50m, "USD", null));
        Assert.Equal(LoanApplicationStatus.Submitted, application.Status);
        Assert.Equal(1, application.Revision);
    }

    [Fact]
    public void AssessEligibility_AppendsHistoryAndAllowsFollowUpOnlyWhenMoreInformationWasRequested()
    {
        var application = CreateSubmittedApplication();
        var reviewerId = Guid.NewGuid();
        var assessedAt = DateTimeOffset.UtcNow;

        var firstAssessment = application.AssessEligibility(
            LoanEligibilityDecision.MoreInformationRequired,
            reviewerId,
            assessedAt,
            "Provide updated income information.");

        Assert.Equal(LoanApplicationStatus.MoreInformationRequired, application.Status);
        Assert.Equal(2, application.Revision);
        Assert.Equal(reviewerId, firstAssessment.ReviewerUserId);
        Assert.Equal(assessedAt, firstAssessment.AssessedAt);
        Assert.Equal(application.OrganizationId, firstAssessment.OrganizationId);
        Assert.Single(application.EligibilityAssessments);

        var secondAssessment = application.AssessEligibility(
            LoanEligibilityDecision.Eligible,
            Guid.NewGuid(),
            assessedAt.AddMinutes(1),
            "Information reviewed.");

        Assert.Equal(LoanApplicationStatus.Eligible, application.Status);
        Assert.Equal(3, application.Revision);
        Assert.Equal(2, application.EligibilityAssessments.Count);
        Assert.Equal(LoanEligibilityDecision.Eligible, secondAssessment.Decision);
        Assert.Throws<InvalidOperationException>(() => application.AssessEligibility(
            LoanEligibilityDecision.NotEligible,
            Guid.NewGuid(),
            assessedAt.AddMinutes(2),
            "A terminal assessment cannot be reassessed."));
        Assert.Equal(2, application.EligibilityAssessments.Count);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void AssessEligibility_EnforcesMakerChecker(bool reviewerIsCreator, bool reviewerIsSubmitter)
    {
        var application = CreateSubmittedApplication();
        var reviewerId = reviewerIsCreator
            ? application.CreatedById!.Value
            : reviewerIsSubmitter
                ? application.SubmittedByUserId!.Value
                : Guid.NewGuid();

        Assert.Throws<InvalidOperationException>(() => application.AssessEligibility(
            LoanEligibilityDecision.Eligible,
            reviewerId,
            DateTimeOffset.UtcNow,
            "Assessment notes."));
        Assert.Equal(LoanApplicationStatus.Submitted, application.Status);
        Assert.Empty(application.EligibilityAssessments);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void AssessEligibility_RequiresNotes(string notes)
    {
        var application = CreateSubmittedApplication();

        Assert.Throws<InvalidOperationException>(() => application.AssessEligibility(
            LoanEligibilityDecision.Eligible,
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            notes));
        Assert.Equal(LoanApplicationStatus.Submitted, application.Status);
    }

    [Fact]
    public void AssessEligibility_RejectsNotesOverMaximumLength()
    {
        var application = CreateSubmittedApplication();

        Assert.Throws<InvalidOperationException>(() => application.AssessEligibility(
            LoanEligibilityDecision.Eligible,
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            new string('x', 1001)));
    }

    [Theory]
    [InlineData(LoanApprovalDecision.Approved, LoanApplicationStatus.Approved)]
    [InlineData(LoanApprovalDecision.Declined, LoanApplicationStatus.Declined)]
    public void RecordApprovalDecision_RecordsOutcomeAndMakesApplicationTerminal(
        LoanApprovalDecision decision,
        LoanApplicationStatus expectedStatus)
    {
        var application = CreateEligibleApplication();
        var approverId = Guid.NewGuid();
        var decidedAt = DateTimeOffset.UtcNow;

        var approval = application.RecordApprovalDecision(
            decision,
            approverId,
            decidedAt,
            "Decision rationale.");

        Assert.Equal(expectedStatus, application.Status);
        Assert.Equal(3, application.Revision);
        Assert.Equal(approverId, approval.ApproverUserId);
        Assert.Equal(decidedAt, approval.DecidedAt);
        Assert.Equal(application.OrganizationId, approval.OrganizationId);
        Assert.Single(application.Approvals);
        Assert.Throws<InvalidOperationException>(() => application.RecordApprovalDecision(
            LoanApprovalDecision.Approved,
            Guid.NewGuid(),
            decidedAt.AddMinutes(1),
            "Duplicate decision."));
        Assert.Single(application.Approvals);
    }

    [Fact]
    public void RecordApprovalDecision_RequiresEligibilityAndSeparateMakerChecker()
    {
        var submitted = CreateSubmittedApplication();
        Assert.Throws<InvalidOperationException>(() => submitted.RecordApprovalDecision(
            LoanApprovalDecision.Approved,
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            "Not yet eligible."));

        var eligible = CreateEligibleApplication();
        var assessorId = eligible.EligibilityAssessments.Single().ReviewerUserId;
        var creatorId = eligible.CreatedById!.Value;
        var submitterId = eligible.SubmittedByUserId!.Value;
        foreach (var disallowedApproverId in new[] { assessorId, creatorId, submitterId })
        {
            Assert.Throws<InvalidOperationException>(() => eligible.RecordApprovalDecision(
                LoanApprovalDecision.Approved,
                disallowedApproverId,
                DateTimeOffset.UtcNow,
                "Must be a separate approver."));
        }

        Assert.Equal(LoanApplicationStatus.Eligible, eligible.Status);
        Assert.Empty(eligible.Approvals);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void RecordApprovalDecision_RequiresNotes(string notes)
    {
        var application = CreateEligibleApplication();

        Assert.Throws<InvalidOperationException>(() => application.RecordApprovalDecision(
            LoanApprovalDecision.Approved,
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            notes));
        Assert.Equal(LoanApplicationStatus.Eligible, application.Status);
    }

    [Fact]
    public void RecordApprovalDecision_RejectsNotesOverMaximumLength()
    {
        var application = CreateEligibleApplication();

        Assert.Throws<InvalidOperationException>(() => application.RecordApprovalDecision(
            LoanApprovalDecision.Approved,
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            new string('x', 1001)));
    }

    [Fact]
    public void AddGuarantor_RecordsSeparateCustomerOnlyForEligibleApplication()
    {
        var application = CreateEligibleApplication();
        var guarantorCustomerId = Guid.NewGuid();

        var guarantor = application.AddGuarantor(
            guarantorCustomerId,
            "  Family member  ",
            "  Information only  ");

        Assert.Equal(guarantorCustomerId, guarantor.GuarantorCustomerId);
        Assert.Equal("Family member", guarantor.Relationship);
        Assert.Equal("Information only", guarantor.Notes);
        Assert.Equal(application.OrganizationId, guarantor.OrganizationId);
        Assert.Equal(3, application.Revision);
        Assert.Throws<InvalidOperationException>(() =>
            application.AddGuarantor(guarantorCustomerId, "Business partner", null));
        Assert.Throws<InvalidOperationException>(() =>
            application.AddGuarantor(application.CustomerId, "Applicant", null));

        application.RecordApprovalDecision(
            LoanApprovalDecision.Approved,
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            "Approved.");
        Assert.Throws<InvalidOperationException>(() =>
            application.AddGuarantor(Guid.NewGuid(), "Friend", null));
    }

    [Fact]
    public void AddCollateral_RecordsDescriptionWithoutFinancialValuation()
    {
        var application = CreateEligibleApplication();
        var ownerCustomerId = Guid.NewGuid();

        var collateral = application.AddCollateral(
            "  Vehicle  ",
            "  Blue vehicle, registration recorded in file  ",
            ownerCustomerId,
            "  Details to be verified  ");

        Assert.Equal("Vehicle", collateral.Type);
        Assert.Equal("Blue vehicle, registration recorded in file", collateral.Description);
        Assert.Equal(ownerCustomerId, collateral.OwnerCustomerId);
        Assert.Equal("Details to be verified", collateral.Notes);
        Assert.Equal(application.OrganizationId, collateral.OrganizationId);
        Assert.Equal(3, application.Revision);

        var noOwnerCollateral = application.AddCollateral("Equipment", "Workshop equipment", null, null);
        Assert.Null(noOwnerCollateral.OwnerCustomerId);
        Assert.Equal(4, application.Revision);
    }

    [Fact]
    public void AddSecurityInformation_RequiresEligibleStatusAndValidDetails()
    {
        var submitted = CreateSubmittedApplication();
        Assert.Throws<InvalidOperationException>(() =>
            submitted.AddGuarantor(Guid.NewGuid(), "Friend", null));
        Assert.Throws<InvalidOperationException>(() =>
            submitted.AddCollateral("Vehicle", "Description", null, null));

        var eligible = CreateEligibleApplication();
        Assert.Throws<InvalidOperationException>(() =>
            eligible.AddGuarantor(Guid.NewGuid(), " ", null));
        Assert.Throws<InvalidOperationException>(() =>
            eligible.AddCollateral(" ", "Description", null, null));
        Assert.Throws<InvalidOperationException>(() =>
            eligible.AddCollateral("Vehicle", " ", null, null));
        Assert.Throws<InvalidOperationException>(() =>
            eligible.AddCollateral("Vehicle", "Description", Guid.Empty, null));
    }

    [Fact]
    public void RecordSanction_StoresManualAmountAndMakesApplicationTerminal()
    {
        var application = CreateApprovedApplication();
        var sanctionerId = Guid.NewGuid();
        var sanctionedAt = DateTimeOffset.UtcNow;

        var sanction = application.RecordSanction(200.125m, sanctionerId, sanctionedAt, "Manual sanction.");

        Assert.Equal(LoanApplicationStatus.Sanctioned, application.Status);
        Assert.Equal(4, application.Revision);
        Assert.Equal(200.125m, sanction.SanctionedAmount);
        Assert.Equal(application.CurrencyCode, sanction.CurrencyCode);
        Assert.Equal(sanctionerId, sanction.SanctionedByUserId);
        Assert.Equal(sanctionedAt, sanction.SanctionedAt);
        Assert.Equal("Manual sanction.", sanction.Notes);
        Assert.Equal(application.OrganizationId, sanction.OrganizationId);
        Assert.Throws<InvalidOperationException>(() =>
            application.RecordSanction(100m, Guid.NewGuid(), sanctionedAt.AddMinutes(1), "Duplicate."));
    }

    [Fact]
    public void RecordSanction_RequiresApprovedStatusAndSeparateSanctioner()
    {
        var eligible = CreateEligibleApplication();
        Assert.Throws<InvalidOperationException>(() =>
            eligible.RecordSanction(100m, Guid.NewGuid(), DateTimeOffset.UtcNow, "Not approved."));

        var application = CreateApprovedApplication();
        var disallowedUsers = new[]
        {
            application.CreatedById!.Value,
            application.SubmittedByUserId!.Value,
            application.EligibilityAssessments.Single().ReviewerUserId,
            application.Approvals.Single().ApproverUserId
        };
        foreach (var disallowedUserId in disallowedUsers)
        {
            Assert.Throws<InvalidOperationException>(() =>
                application.RecordSanction(100m, disallowedUserId, DateTimeOffset.UtcNow, "Separate duties."));
        }
        Assert.Equal(LoanApplicationStatus.Approved, application.Status);
        Assert.Null(application.Sanction);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(250.0001)]
    [InlineData(1.23456)]
    public void RecordSanction_RejectsInvalidOrExcessiveAmounts(decimal amount)
    {
        var application = CreateApprovedApplication();

        Assert.Throws<InvalidOperationException>(() =>
            application.RecordSanction(amount, Guid.NewGuid(), DateTimeOffset.UtcNow, "Amount check."));
        Assert.Equal(LoanApplicationStatus.Approved, application.Status);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void RecordSanction_RequiresNotes(string notes)
    {
        var application = CreateApprovedApplication();

        Assert.Throws<InvalidOperationException>(() =>
            application.RecordSanction(100m, Guid.NewGuid(), DateTimeOffset.UtcNow, notes));
    }

    [Fact]
    public void RecordDisbursement_RecordsOneTrackingEntryAndMakesApplicationTerminal()
    {
        var application = CreateSanctionedApplication();
        var recorderId = Guid.NewGuid();
        var recordedAt = DateTimeOffset.UtcNow;

        var record = application.RecordDisbursement(150.125m, recorderId, recordedAt, "Manual record only.");

        Assert.Equal(LoanApplicationStatus.DisbursementRecorded, application.Status);
        Assert.Equal(5, application.Revision);
        Assert.Equal(150.125m, record.Amount);
        Assert.Equal(application.Sanction!.CurrencyCode, record.CurrencyCode);
        Assert.Equal(recorderId, record.RecordedByUserId);
        Assert.Equal(recordedAt, record.RecordedAt);
        Assert.Equal("Manual record only.", record.Notes);
        Assert.Equal(application.OrganizationId, record.OrganizationId);
        Assert.Throws<InvalidOperationException>(() =>
            application.RecordDisbursement(10m, Guid.NewGuid(), recordedAt.AddMinutes(1), "Duplicate."));
    }

    [Fact]
    public void RecordDisbursement_RequiresSanctionAndSeparateRecorder()
    {
        var approved = CreateApprovedApplication();
        Assert.Throws<InvalidOperationException>(() =>
            approved.RecordDisbursement(100m, Guid.NewGuid(), DateTimeOffset.UtcNow, "Not sanctioned."));

        var application = CreateSanctionedApplication();
        var disallowedUsers = new[]
        {
            application.CreatedById!.Value,
            application.SubmittedByUserId!.Value,
            application.EligibilityAssessments.Single().ReviewerUserId,
            application.Approvals.Single().ApproverUserId,
            application.Sanction!.SanctionedByUserId
        };
        foreach (var disallowedUserId in disallowedUsers)
        {
            Assert.Throws<InvalidOperationException>(() =>
                application.RecordDisbursement(100m, disallowedUserId, DateTimeOffset.UtcNow, "Separate duties."));
        }

        Assert.Equal(LoanApplicationStatus.Sanctioned, application.Status);
        Assert.Null(application.DisbursementRecord);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(200.0001)]
    [InlineData(1.23456)]
    public void RecordDisbursement_RejectsInvalidOrExcessiveAmounts(decimal amount)
    {
        var application = CreateSanctionedApplication();

        Assert.Throws<InvalidOperationException>(() =>
            application.RecordDisbursement(amount, Guid.NewGuid(), DateTimeOffset.UtcNow, "Amount check."));
        Assert.Equal(LoanApplicationStatus.Sanctioned, application.Status);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void RecordDisbursement_RequiresNotes(string notes)
    {
        var application = CreateSanctionedApplication();

        Assert.Throws<InvalidOperationException>(() =>
            application.RecordDisbursement(100m, Guid.NewGuid(), DateTimeOffset.UtcNow, notes));
    }

    [Fact]
    public void RecordDisbursement_RejectsNotesOverMaximumLength()
    {
        var application = CreateSanctionedApplication();

        Assert.Throws<InvalidOperationException>(() =>
            application.RecordDisbursement(100m, Guid.NewGuid(), DateTimeOffset.UtcNow, new string('x', 1001)));
    }

    [Fact]
    public void RecordRepaymentSchedule_RecordsChronologicalPrincipalInstallments()
    {
        var application = CreateDisbursementRecordedApplication();
        var recorderId = Guid.NewGuid();
        var recordedAt = DateTimeOffset.UtcNow;
        var firstDueDate = new DateOnly(2027, 1, 15);
        var secondDueDate = new DateOnly(2027, 2, 15);

        var schedule = application.RecordRepaymentSchedule(
            [
                new LoanApplicationRepaymentInstallmentInput(firstDueDate, 75.125m),
                new LoanApplicationRepaymentInstallmentInput(secondDueDate, 75.125m)
            ],
            recorderId,
            recordedAt,
            "Manually entered principal schedule.");

        Assert.Equal(LoanApplicationStatus.RepaymentScheduleRecorded, application.Status);
        Assert.Equal(6, application.Revision);
        Assert.Equal(150.25m, schedule.TotalPrincipal);
        Assert.Equal(application.DisbursementRecord!.CurrencyCode, schedule.CurrencyCode);
        Assert.Equal(recorderId, schedule.RecordedByUserId);
        Assert.Equal(recordedAt, schedule.RecordedAt);
        Assert.Equal("Manually entered principal schedule.", schedule.Notes);
        Assert.Equal(application.OrganizationId, schedule.OrganizationId);
        Assert.Collection(
            schedule.Installments,
            first =>
            {
                Assert.Equal(1, first.InstallmentNumber);
                Assert.Equal(firstDueDate, first.DueDate);
                Assert.Equal(75.125m, first.PrincipalAmount);
                Assert.Equal(application.OrganizationId, first.OrganizationId);
            },
            second =>
            {
                Assert.Equal(2, second.InstallmentNumber);
                Assert.Equal(secondDueDate, second.DueDate);
                Assert.Equal(75.125m, second.PrincipalAmount);
            });
        Assert.Throws<InvalidOperationException>(() => application.RecordRepaymentSchedule(
            [new LoanApplicationRepaymentInstallmentInput(new DateOnly(2027, 3, 15), 150.25m)],
            Guid.NewGuid(),
            recordedAt.AddMinutes(1),
            "Duplicate schedule."));
    }

    [Fact]
    public void RecordRepaymentSchedule_RequiresDisbursementAndSeparateRecorder()
    {
        var sanctioned = CreateSanctionedApplication();
        Assert.Throws<InvalidOperationException>(() => sanctioned.RecordRepaymentSchedule(
            [new LoanApplicationRepaymentInstallmentInput(new DateOnly(2027, 1, 15), 150.25m)],
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            "No disbursement entry."));

        var application = CreateDisbursementRecordedApplication();
        var disallowedUsers = new[]
        {
            application.CreatedById!.Value,
            application.SubmittedByUserId!.Value,
            application.EligibilityAssessments.Single().ReviewerUserId,
            application.Approvals.Single().ApproverUserId,
            application.Sanction!.SanctionedByUserId,
            application.DisbursementRecord!.RecordedByUserId
        };
        foreach (var disallowedUserId in disallowedUsers)
        {
            Assert.Throws<InvalidOperationException>(() => application.RecordRepaymentSchedule(
                [new LoanApplicationRepaymentInstallmentInput(new DateOnly(2027, 1, 15), 150.25m)],
                disallowedUserId,
                DateTimeOffset.UtcNow,
                "Separate duties."));
        }

        Assert.Equal(LoanApplicationStatus.DisbursementRecorded, application.Status);
        Assert.Null(application.RepaymentSchedule);
    }

    [Fact]
    public void RecordRepaymentSchedule_RequiresExactTotalAndChronologicalPositiveInstallments()
    {
        var application = CreateDisbursementRecordedApplication();
        var recorderId = Guid.NewGuid();
        var recordedAt = DateTimeOffset.UtcNow;

        Assert.Throws<InvalidOperationException>(() => application.RecordRepaymentSchedule(
            [],
            recorderId,
            recordedAt,
            "No installments."));
        Assert.Throws<InvalidOperationException>(() => application.RecordRepaymentSchedule(
            [
                new LoanApplicationRepaymentInstallmentInput(new DateOnly(2027, 1, 15), 75m),
                new LoanApplicationRepaymentInstallmentInput(new DateOnly(2027, 2, 15), 75m)
            ],
            recorderId,
            recordedAt,
            "Total is short."));
        Assert.Throws<InvalidOperationException>(() => application.RecordRepaymentSchedule(
            [
                new LoanApplicationRepaymentInstallmentInput(new DateOnly(2027, 1, 15), 100m),
                new LoanApplicationRepaymentInstallmentInput(new DateOnly(2027, 2, 15), 100m)
            ],
            recorderId,
            recordedAt,
            "Total is excessive."));
        Assert.Throws<InvalidOperationException>(() => application.RecordRepaymentSchedule(
            [
                new LoanApplicationRepaymentInstallmentInput(new DateOnly(2027, 1, 15), 100m),
                new LoanApplicationRepaymentInstallmentInput(new DateOnly(2027, 1, 15), 50.25m)
            ],
            recorderId,
            recordedAt,
            "Dates repeat."));
        Assert.Throws<InvalidOperationException>(() => application.RecordRepaymentSchedule(
            [new LoanApplicationRepaymentInstallmentInput(new DateOnly(2027, 1, 15), 0m)],
            recorderId,
            recordedAt,
            "Amount is zero."));
        Assert.Equal(LoanApplicationStatus.DisbursementRecorded, application.Status);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void RecordRepaymentSchedule_RequiresNotes(string notes)
    {
        var application = CreateDisbursementRecordedApplication();

        Assert.Throws<InvalidOperationException>(() => application.RecordRepaymentSchedule(
            [new LoanApplicationRepaymentInstallmentInput(new DateOnly(2027, 1, 15), 150.25m)],
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            notes));
    }

    [Fact]
    public void RecordRepaymentEntry_AllowsPartialPaymentsButCapsInstallmentAndSupportsSafeRetries()
    {
        var application = CreateScheduledApplication();
        var installment = application.RepaymentSchedule!.Installments.First();
        var recorderId = Guid.NewGuid();
        var idempotencyKey = Guid.NewGuid();
        var paymentDate = new DateOnly(2027, 1, 15);
        var recordedAt = DateTimeOffset.UtcNow;

        var firstEntry = application.RecordRepaymentEntry(
            installment.Id,
            40.125m,
            paymentDate,
            idempotencyKey,
            recorderId,
            recordedAt,
            "First tracking entry.");

        Assert.Equal(LoanApplicationStatus.RepaymentRecorded, application.Status);
        Assert.Equal(7, application.Revision);
        Assert.Equal(application.Id, firstEntry.LoanApplicationId);
        Assert.Equal(installment.Id, firstEntry.InstallmentId);
        Assert.Equal(40.125m, firstEntry.Amount);
        Assert.Equal(paymentDate, firstEntry.PaymentDate);
        Assert.Equal(idempotencyKey, firstEntry.IdempotencyKey);
        Assert.Equal(recorderId, firstEntry.RecordedByUserId);
        Assert.Equal(recordedAt, firstEntry.RecordedAt);
        Assert.Equal("First tracking entry.", firstEntry.Notes);

        var retry = application.RecordRepaymentEntry(
            installment.Id,
            40.125m,
            paymentDate,
            idempotencyKey,
            recorderId,
            recordedAt.AddMinutes(1),
            "First tracking entry.");
        Assert.Same(firstEntry, retry);
        Assert.Equal(7, application.Revision);
        Assert.Throws<InvalidOperationException>(() => application.RecordRepaymentEntry(
            installment.Id,
            40.125m,
            paymentDate,
            idempotencyKey,
            recorderId,
            recordedAt.AddMinutes(1),
            "Different request details."));
        Assert.Throws<InvalidOperationException>(() => application.RecordRepaymentEntry(
            installment.Id,
            60m,
            paymentDate,
            Guid.NewGuid(),
            recorderId,
            recordedAt.AddMinutes(1),
            "Exceeds remaining principal."));

        var secondEntry = application.RecordRepaymentEntry(
            installment.Id,
            59.875m,
            paymentDate,
            Guid.NewGuid(),
            recorderId,
            recordedAt.AddMinutes(2),
            "Second tracking entry.");
        Assert.Equal(8, application.Revision);
        Assert.Equal(100m, installment.RepaymentEntries.Sum(x => x.Amount));
        Assert.Throws<InvalidOperationException>(() => application.RecordRepaymentEntry(
            installment.Id,
            0.0001m,
            paymentDate,
            Guid.NewGuid(),
            recorderId,
            recordedAt.AddMinutes(3),
            "No remaining principal."));
        Assert.Throws<InvalidOperationException>(() => application.RecordRepaymentEntry(
            installment.Id,
            1m,
            default,
            Guid.NewGuid(),
            recorderId,
            recordedAt.AddMinutes(4),
            "Missing payment date."));
        Assert.Equal(59.875m, secondEntry.Amount);
    }

    [Fact]
    public void RecordRepaymentEntry_RequiresScheduleInstallmentAndSeparateRecorder()
    {
        var noSchedule = CreateDisbursementRecordedApplication();
        Assert.Throws<InvalidOperationException>(() => noSchedule.RecordRepaymentEntry(
            Guid.NewGuid(), 1m, new DateOnly(2027, 1, 15), Guid.NewGuid(), Guid.NewGuid(),
            DateTimeOffset.UtcNow, "No schedule."));

        var application = CreateScheduledApplication();
        var installment = application.RepaymentSchedule!.Installments.First();
        var disallowedUsers = new[]
        {
            application.CreatedById!.Value,
            application.SubmittedByUserId!.Value,
            application.EligibilityAssessments.Single().ReviewerUserId,
            application.Approvals.Single().ApproverUserId,
            application.Sanction!.SanctionedByUserId,
            application.DisbursementRecord!.RecordedByUserId,
            application.RepaymentSchedule.RecordedByUserId
        };
        foreach (var disallowedUserId in disallowedUsers)
        {
            Assert.Throws<InvalidOperationException>(() => application.RecordRepaymentEntry(
                installment.Id,
                1m,
                new DateOnly(2027, 1, 15),
                Guid.NewGuid(),
                disallowedUserId,
                DateTimeOffset.UtcNow,
                "Separate duties."));
        }
        Assert.Throws<InvalidOperationException>(() => application.RecordRepaymentEntry(
            Guid.NewGuid(),
            1m,
            new DateOnly(2027, 1, 15),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            "Unknown installment."));
        Assert.Equal(LoanApplicationStatus.RepaymentScheduleRecorded, application.Status);
    }

    [Fact]
    public void ConfirmRepaymentEntryReceipt_RequiresDifferentStaffAndIsIdempotent()
    {
        var application = CreateScheduledApplication();
        var installment = application.RepaymentSchedule!.Installments.First();
        var recordedByUserId = Guid.NewGuid();
        var entry = application.RecordRepaymentEntry(
            installment.Id,
            40m,
            new DateOnly(2027, 1, 15),
            Guid.NewGuid(),
            recordedByUserId,
            DateTimeOffset.UtcNow,
            "Tracking entry.");
        var revision = application.Revision;
        var confirmerUserId = Guid.NewGuid();
        var confirmedAt = DateTimeOffset.UtcNow;

        var confirmation = application.ConfirmRepaymentEntryReceipt(
            entry.Id,
            confirmerUserId,
            confirmedAt,
            "Receipt evidence reviewed.");

        Assert.Same(confirmation, entry.ReceiptConfirmation);
        Assert.Equal(application.OrganizationId, confirmation.OrganizationId);
        Assert.Equal(entry.Id, confirmation.RepaymentEntryId);
        Assert.Equal(confirmerUserId, confirmation.ConfirmedByUserId);
        Assert.Equal(confirmedAt, confirmation.ConfirmedAt);
        Assert.Equal("Receipt evidence reviewed.", confirmation.EvidenceNotes);
        Assert.Equal(revision + 1, application.Revision);

        var retry = application.ConfirmRepaymentEntryReceipt(
            entry.Id,
            confirmerUserId,
            confirmedAt.AddMinutes(1),
            "Receipt evidence reviewed.");
        Assert.Same(confirmation, retry);
        Assert.Equal(revision + 1, application.Revision);

        Assert.Throws<InvalidOperationException>(() => application.ConfirmRepaymentEntryReceipt(
            entry.Id,
            Guid.NewGuid(),
            confirmedAt.AddMinutes(2),
            "A different confirmation."));
        Assert.Throws<InvalidOperationException>(() => application.ConfirmRepaymentEntryReceipt(
            entry.Id,
            recordedByUserId,
            confirmedAt.AddMinutes(2),
            "The tracking-entry recorder cannot confirm it."));
        Assert.Throws<InvalidOperationException>(() => application.ConfirmRepaymentEntryReceipt(
            Guid.NewGuid(),
            Guid.NewGuid(),
            confirmedAt,
            "Unknown entry."));
    }

    [Fact]
    public void ConfirmRepaymentEntryReceipt_RejectsPriorWorkflowActorsAndInvalidEvidence()
    {
        var application = CreateScheduledApplication();
        var installment = application.RepaymentSchedule!.Installments.First();
        var entry = application.RecordRepaymentEntry(
            installment.Id,
            10m,
            new DateOnly(2027, 1, 15),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            "Tracking entry.");
        var disallowedUsers = new[]
        {
            application.CreatedById!.Value,
            application.SubmittedByUserId!.Value,
            application.EligibilityAssessments.Single().ReviewerUserId,
            application.Approvals.Single().ApproverUserId,
            application.Sanction!.SanctionedByUserId,
            application.DisbursementRecord!.RecordedByUserId,
            application.RepaymentSchedule.RecordedByUserId
        };

        foreach (var disallowedUserId in disallowedUsers)
        {
            Assert.Throws<InvalidOperationException>(() => application.ConfirmRepaymentEntryReceipt(
                entry.Id,
                disallowedUserId,
                DateTimeOffset.UtcNow,
                "Separate duties."));
        }

        Assert.Throws<InvalidOperationException>(() => application.ConfirmRepaymentEntryReceipt(
            entry.Id,
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            " "));
        Assert.Throws<InvalidOperationException>(() => application.ConfirmRepaymentEntryReceipt(
            entry.Id,
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            new string('x', 1001)));
        Assert.Equal(LoanApplicationStatus.RepaymentRecorded, application.Status);
        Assert.Null(entry.ReceiptConfirmation);
    }

    [Fact]
    public void RestructuringRequestsAndAssessmentsAreAppendOnlyWithoutChangingLoanTerms()
    {
        var application = CreateScheduledApplication();
        var schedule = application.RepaymentSchedule;
        var status = application.Status;
        var requestKey = Guid.NewGuid();
        var requestUserId = Guid.NewGuid();
        var requestedAt = DateTimeOffset.UtcNow;

        var request = application.RecordRestructuringRequest(
            requestKey,
            requestUserId,
            requestedAt,
            "Customer asked to discuss repayment timing.");

        Assert.Equal(application.OrganizationId, request.OrganizationId);
        Assert.Equal(application.Id, request.LoanApplicationId);
        Assert.Equal(requestKey, request.IdempotencyKey);
        Assert.Equal(requestUserId, request.RequestedByUserId);
        Assert.Equal("Customer asked to discuss repayment timing.", request.RequestNotes);
        Assert.Same(schedule, application.RepaymentSchedule);
        Assert.Equal(status, application.Status);

        var revision = application.Revision;
        Assert.Same(request, application.RecordRestructuringRequest(
            requestKey,
            requestUserId,
            requestedAt.AddMinutes(1),
            "Customer asked to discuss repayment timing."));
        Assert.Equal(revision, application.Revision);

        var assessorUserId = Guid.NewGuid();
        var assessedAt = DateTimeOffset.UtcNow;
        var assessment = application.AssessRestructuringRequest(
            request.Id,
            assessorUserId,
            assessedAt,
            "Reviewed for follow-up; no schedule change approved.");

        Assert.Same(assessment, request.Assessment);
        Assert.Equal(request.Id, assessment.RestructuringRequestId);
        Assert.Equal(assessorUserId, assessment.AssessedByUserId);
        Assert.Equal("Reviewed for follow-up; no schedule change approved.", assessment.AssessmentNotes);
        Assert.Same(schedule, application.RepaymentSchedule);
        Assert.Equal(status, application.Status);
        Assert.Same(assessment, application.AssessRestructuringRequest(
            request.Id,
            assessorUserId,
            assessedAt.AddMinutes(1),
            "Reviewed for follow-up; no schedule change approved."));
        Assert.Throws<InvalidOperationException>(() => application.AssessRestructuringRequest(
            request.Id,
            Guid.NewGuid(),
            assessedAt.AddMinutes(2),
            "A different assessment."));

        var secondRequest = application.RecordRestructuringRequest(
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            "Second request.");
        Assert.NotEqual(request.Id, secondRequest.Id);
        Assert.Equal(2, application.RestructuringRequests.Count);
        Assert.Equal(status, application.Status);
        Assert.Same(schedule, application.RepaymentSchedule);
    }

    [Fact]
    public void RestructuringRequestAndAssessmentRequireScheduleNotesAndSeparateStaff()
    {
        var noSchedule = CreateDisbursementRecordedApplication();
        Assert.Throws<InvalidOperationException>(() => noSchedule.RecordRestructuringRequest(
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            "No schedule."));

        var application = CreateScheduledApplication();
        var request = application.RecordRestructuringRequest(
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            "Request.");

        Assert.Throws<InvalidOperationException>(() => application.RecordRestructuringRequest(
            Guid.Empty,
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            "Missing idempotency key."));
        Assert.Throws<InvalidOperationException>(() => application.RecordRestructuringRequest(
            Guid.NewGuid(),
            application.CreatedById!.Value,
            DateTimeOffset.UtcNow,
            "Prior workflow actor."));
        Assert.Throws<InvalidOperationException>(() => application.RecordRestructuringRequest(
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            " "));
        Assert.Throws<InvalidOperationException>(() => application.AssessRestructuringRequest(
            request.Id,
            request.RequestedByUserId,
            DateTimeOffset.UtcNow,
            "Same staff."));
        Assert.Throws<InvalidOperationException>(() => application.AssessRestructuringRequest(
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            "Unknown request."));
        Assert.Throws<InvalidOperationException>(() => application.AssessRestructuringRequest(
            request.Id,
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            " "));
        Assert.Throws<InvalidOperationException>(() => application.AssessRestructuringRequest(
            request.Id,
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            new string('x', 1001)));
        Assert.Null(request.Assessment);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(100.0001)]
    [InlineData(1.23456)]
    public void RecordRepaymentEntry_RejectsInvalidInstallmentAmounts(decimal amount)
    {
        var application = CreateScheduledApplication();
        var installment = application.RepaymentSchedule!.Installments.First();

        Assert.Throws<InvalidOperationException>(() => application.RecordRepaymentEntry(
            installment.Id,
            amount,
            new DateOnly(2027, 1, 15),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            "Amount validation."));
        Assert.Equal(LoanApplicationStatus.RepaymentScheduleRecorded, application.Status);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void RecordRepaymentEntry_RequiresNotes(string notes)
    {
        var application = CreateScheduledApplication();
        var installment = application.RepaymentSchedule!.Installments.First();

        Assert.Throws<InvalidOperationException>(() => application.RecordRepaymentEntry(
            installment.Id,
            1m,
            new DateOnly(2027, 1, 15),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            notes));
    }

    private static LoanApplication CreateScheduledApplication()
    {
        var application = CreateDisbursementRecordedApplication();
        application.RecordRepaymentSchedule(
            [
                new LoanApplicationRepaymentInstallmentInput(new DateOnly(2027, 1, 15), 100m),
                new LoanApplicationRepaymentInstallmentInput(new DateOnly(2027, 2, 15), 50.25m)
            ],
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            "Manual principal schedule.");
        return application;
    }

    private static LoanApplication CreateDisbursementRecordedApplication()
    {
        var application = CreateSanctionedApplication();
        application.RecordDisbursement(150.25m, Guid.NewGuid(), DateTimeOffset.UtcNow, "Tracking record.");
        return application;
    }

    private static LoanApplication CreateSanctionedApplication()
    {
        var application = CreateApprovedApplication();
        application.RecordSanction(200m, Guid.NewGuid(), DateTimeOffset.UtcNow, "Sanctioned.");
        return application;
    }

    private static LoanApplication CreateApprovedApplication()
    {
        var application = CreateEligibleApplication();
        application.RecordApprovalDecision(
            LoanApprovalDecision.Approved,
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            "Approved.");
        return application;
    }

    private static LoanApplication CreateEligibleApplication()
    {
        var application = CreateSubmittedApplication();
        application.AssessEligibility(
            LoanEligibilityDecision.Eligible,
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            "Eligibility assessed.");
        return application;
    }

    private static LoanApplication CreateSubmittedApplication()
    {
        var application = new LoanApplication
        {
            OrganizationId = Guid.NewGuid(),
            CreatedById = Guid.NewGuid(),
            CustomerId = Guid.NewGuid(),
            RequestedAmount = 250m,
            CurrencyCode = "USD"
        };
        application.Submit(Guid.NewGuid(), DateTimeOffset.UtcNow);
        return application;
    }
}
