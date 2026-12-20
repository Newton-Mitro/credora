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
    public void RecordApprovalDecision_AllowsEligibilityReviewerButNotApplicationMaker()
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
        foreach (var makerId in new[] { creatorId, submitterId })
        {
            Assert.Throws<InvalidOperationException>(() => eligible.RecordApprovalDecision(
                LoanApprovalDecision.Approved,
                makerId,
                DateTimeOffset.UtcNow,
                "The application maker cannot approve."));
        }

        var approval = eligible.RecordApprovalDecision(
            LoanApprovalDecision.Approved,
            assessorId,
            DateTimeOffset.UtcNow,
            "The eligibility reviewer may also approve.");

        Assert.Equal(LoanApplicationStatus.Approved, eligible.Status);
        Assert.Equal(assessorId, approval.ApproverUserId);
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

        var sanction = application.RecordSanction(
            200.125m,
            24,
            application.LoanProductPolicyVersion!,
            sanctionerId,
            sanctionedAt,
            "Manual sanction.");

        Assert.Equal(LoanApplicationStatus.Sanctioned, application.Status);
        Assert.Equal(4, application.Revision);
        Assert.Equal(200.125m, sanction.SanctionedAmount);
        Assert.Equal(24, sanction.TermMonths);
        Assert.Equal(application.CurrencyCode, sanction.CurrencyCode);
        Assert.Equal(sanctionerId, sanction.SanctionedByUserId);
        Assert.Equal(sanctionedAt, sanction.SanctionedAt);
        Assert.Equal("Manual sanction.", sanction.Notes);
        Assert.Equal(application.OrganizationId, sanction.OrganizationId);
        Assert.Throws<InvalidOperationException>(() =>
            application.RecordSanction(
                100m, 24, application.LoanProductPolicyVersion!, Guid.NewGuid(),
                sanctionedAt.AddMinutes(1), "Duplicate."));
    }

    [Fact]
    public void RecordSanction_RequiresApprovalAndAllowsTheSecondStaffMemberToSanction()
    {
        var eligible = CreateEligibleApplication();
        Assert.Throws<InvalidOperationException>(() =>
            eligible.RecordSanction(
                100m, 24, eligible.LoanProductPolicyVersion!, Guid.NewGuid(),
                DateTimeOffset.UtcNow, "Not approved."));

        var application = CreateApprovedApplication();
        foreach (var makerId in new[]
        {
            application.CreatedById!.Value,
            application.SubmittedByUserId!.Value
        }.Distinct())
        {
            Assert.Throws<InvalidOperationException>(() =>
                application.RecordSanction(
                    100m, 24, application.LoanProductPolicyVersion!, makerId,
                    DateTimeOffset.UtcNow, "The application maker cannot sanction."));
        }

        var sanctionerId = application.Approvals.Single().ApproverUserId;
        var sanction = application.RecordSanction(
            100m,
            24,
            application.LoanProductPolicyVersion!,
            sanctionerId,
            DateTimeOffset.UtcNow,
            "The approval staff member may also sanction.");

        Assert.Equal(LoanApplicationStatus.Sanctioned, application.Status);
        Assert.Equal(sanctionerId, sanction.SanctionedByUserId);
    }

    [Fact]
    public void RecordSanction_RequiresCompleteEffectivePolicyAndInRangeTerm()
    {
        var application = CreateApprovedApplication();
        var policy = application.LoanProductPolicyVersion!;
        var sanctionerId = Guid.NewGuid();

        Assert.Throws<InvalidOperationException>(() =>
            application.RecordSanction(100m, 0, policy, sanctionerId, DateTimeOffset.UtcNow, "No term."));
        Assert.Throws<InvalidOperationException>(() =>
            application.RecordSanction(100m, 5, policy, sanctionerId, DateTimeOffset.UtcNow, "Too short."));
        Assert.Throws<InvalidOperationException>(() =>
            application.RecordSanction(100m, 61, policy, sanctionerId, DateTimeOffset.UtcNow, "Too long."));

        var incompletePolicy = LoanProductPolicyVersion.FromProduct(
            new LoanProduct
            {
                Id = application.LoanProductId,
                OrganizationId = application.OrganizationId
            },
            DateTimeOffset.UtcNow);
        Assert.Throws<InvalidOperationException>(() => incompletePolicy.ValidateSanctionTerm(24));
        policy.ValidateSanctionTerm(6);
        policy.ValidateSanctionTerm(60);
        Assert.Null(application.Sanction);
        Assert.Equal(LoanApplicationStatus.Approved, application.Status);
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
            application.RecordSanction(
                amount, 24, application.LoanProductPolicyVersion!, Guid.NewGuid(),
                DateTimeOffset.UtcNow, "Amount check."));
        Assert.Equal(LoanApplicationStatus.Approved, application.Status);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void RecordSanction_RequiresNotes(string notes)
    {
        var application = CreateApprovedApplication();

        Assert.Throws<InvalidOperationException>(() =>
            application.RecordSanction(
                100m, 24, application.LoanProductPolicyVersion!, Guid.NewGuid(),
                DateTimeOffset.UtcNow, notes));
    }

    [Fact]
    public void RequestDisbursement_CreatesPendingRequestWithoutCompletingApplication()
    {
        var application = CreateSanctionedApplication();
        var recorderId = Guid.NewGuid();
        var recordedAt = DateTimeOffset.UtcNow;
        var receivableAccountId = Guid.NewGuid();
        var fundingAccountId = Guid.NewGuid();
        var tellerSessionId = Guid.NewGuid();
        var idempotencyKey = Guid.NewGuid();

        var request = application.RequestDisbursement(
            idempotencyKey,
            150.125m,
            LoanDisbursementChannel.TellerCash,
            receivableAccountId,
            fundingAccountId,
            tellerSessionId,
            null,
            null,
            recorderId,
            recordedAt,
            "Payout request.");

        Assert.Equal(LoanApplicationStatus.Sanctioned, application.Status);
        Assert.Equal(5, application.Revision);
        Assert.Equal(150.125m, request.Amount);
        Assert.Equal(application.Sanction!.CurrencyCode, request.CurrencyCode);
        Assert.Equal(recorderId, request.RequestedByUserId);
        Assert.Equal(recordedAt, request.RequestedAt);
        Assert.Equal(LoanDisbursementRequestStatus.Pending, request.Status);
        Assert.Equal(receivableAccountId, request.LoanReceivableAccountId);
        Assert.Equal(fundingAccountId, request.FundingAccountId);
        Assert.Equal(tellerSessionId, request.TellerSessionId);
        Assert.Equal(idempotencyKey, request.IdempotencyKey);
        Assert.Equal(application.OrganizationId, request.OrganizationId);
        Assert.Null(application.DisbursementRecord);
        Assert.Same(request, application.RequestDisbursement(
            idempotencyKey,
            150.125m,
            LoanDisbursementChannel.TellerCash,
            receivableAccountId,
            fundingAccountId,
            tellerSessionId,
            null,
            null,
            recorderId,
            recordedAt.AddMinutes(1),
            "Payout request."));
        Assert.Throws<InvalidOperationException>(() =>
            application.RequestDisbursement(
                Guid.NewGuid(), 10m, LoanDisbursementChannel.TellerCash, receivableAccountId,
                fundingAccountId, Guid.NewGuid(), null, null, Guid.NewGuid(),
                recordedAt.AddMinutes(1), "Duplicate."));
    }

    [Fact]
    public void RequestDisbursement_BankTransferStoresTransferReferenceAndDate()
    {
        var application = CreateSanctionedApplication();
        var fundingAccountId = Guid.NewGuid();
        var transferDate = new DateOnly(2027, 2, 15);

        var request = application.RequestDisbursement(
            Guid.NewGuid(),
            100m,
            LoanDisbursementChannel.BankTransfer,
            Guid.NewGuid(),
            fundingAccountId,
            null,
            "  BANK-REF-123  ",
            transferDate,
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            "Manual bank transfer.");

        Assert.Equal(fundingAccountId, request.FundingAccountId);
        Assert.Null(request.TellerSessionId);
        Assert.Equal("BANK-REF-123", request.BankTransferReference);
        Assert.Equal(transferDate, request.BankTransferDate);
    }

    [Fact]
    public void ApproveDisbursementRequest_CreatesLedgerLinkedRecordAndMakesApplicationTerminal()
    {
        var application = CreateSanctionedApplication();
        var request = RequestTellerCashDisbursement(application, 150.125m);
        var approverId = Guid.NewGuid();
        var approvedAt = DateTimeOffset.UtcNow;
        var transactionDate = new DateOnly(2027, 2, 15);
        var journalPostingId = Guid.NewGuid();

        var record = application.ApproveDisbursementRequest(
            request.Id, approverId, approvedAt, transactionDate, journalPostingId);

        Assert.Equal(LoanApplicationStatus.DisbursementRecorded, application.Status);
        Assert.Equal(6, application.Revision);
        Assert.Equal(LoanDisbursementRequestStatus.Posted, request.Status);
        Assert.Equal(150.125m, record.Amount);
        Assert.Equal(application.Sanction!.CurrencyCode, record.CurrencyCode);
        Assert.Equal(request.RequestedByUserId, record.RecordedByUserId);
        Assert.Equal(request.RequestedAt, record.RecordedAt);
        Assert.Equal(approverId, record.ApprovedByUserId);
        Assert.Equal(approvedAt, record.ApprovedAt);
        Assert.Equal(transactionDate, record.TransactionDate);
        Assert.Equal(journalPostingId, record.JournalPostingId);
        Assert.Equal("Payout request.", record.Notes);
        Assert.Equal(application.OrganizationId, record.OrganizationId);
    }

    [Fact]
    public void LoanAccount_OpensWithPostedPrincipalAndLinkedSubledgerEntry()
    {
        var application = CreateSanctionedApplication();
        var request = RequestTellerCashDisbursement(application, 125.5m);
        var openedAt = DateTimeOffset.UtcNow;
        var openedByUserId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var transactionDate = new DateOnly(2027, 3, 10);
        var journalPostingId = Guid.NewGuid();
        application.ApproveDisbursementRequest(
            request.Id,
            openedByUserId,
            openedAt,
            transactionDate,
            journalPostingId);

        var product = new LoanProduct
        {
            Id = application.LoanProductId,
            OrganizationId = application.OrganizationId,
            InterestIncomeAccountId = Guid.NewGuid(),
            ProcessingFeeIncomeAccountId = Guid.NewGuid()
        };
        var account = LoanAccount.OpenFromPostedDisbursement(
            application,
            product,
            0m,
            branchId,
            openedByUserId,
            openedAt);

        Assert.Equal(application.Id, account.LoanApplicationId);
        Assert.Equal(application.CustomerId, account.CustomerId);
        Assert.Equal(application.LoanProductId, account.LoanProductId);
        Assert.Equal(application.LoanProductPolicyVersionId, account.LoanProductPolicyVersionId);
        Assert.Equal(branchId, account.BranchId);
        Assert.StartsWith("LA-", account.AccountReference);
        Assert.Equal(125.5m, account.DisbursedPrincipal);
        Assert.Equal(125.5m, account.PrincipalOutstanding);
        Assert.Equal(0m, account.AccruedInterest);
        Assert.Equal(0m, account.OutstandingCharges);
        Assert.Equal(125.5m, account.TotalOutstanding);
        Assert.Equal(LoanAccountStatus.Active, account.Status);
        Assert.Equal(openedAt, account.OpenedAt);
        Assert.Equal(openedByUserId, account.OpenedByUserId);
        var entry = Assert.Single(account.SubledgerEntries);
        Assert.Equal(request.Id, entry.LoanApplicationDisbursementRequestId);
        Assert.Equal(request.IdempotencyKey, entry.IdempotencyKey);
        Assert.Equal(LoanAccountSubledgerEntryType.Disbursement, entry.Type);
        Assert.Equal(125.5m, entry.Amount);
        Assert.Equal(125.5m, entry.PrincipalDelta);
        Assert.Equal(0m, entry.InterestDelta);
        Assert.Equal(0m, entry.ChargesDelta);
        Assert.Equal(transactionDate, entry.TransactionDate);
        Assert.Equal(journalPostingId, entry.JournalPostingId);
    }

    [Fact]
    public void RequestDisbursement_RequiresSanctionAndSupportsTwoPersonApproval()
    {
        var approved = CreateApprovedApplication();
        Assert.Throws<InvalidOperationException>(() =>
            RequestTellerCashDisbursement(approved, 100m));

        var application = CreateSanctionedApplication();
        var makerId = application.CreatedById!.Value;
        var checkerId = application.EligibilityAssessments.Single().ReviewerUserId;
        var request = RequestTellerCashDisbursement(application, 100m, makerId);
        var record = application.ApproveDisbursementRequest(
            request.Id,
            checkerId,
            DateTimeOffset.UtcNow,
            new DateOnly(2027, 1, 15),
            Guid.NewGuid());

        Assert.Equal(makerId, request.RequestedByUserId);
        Assert.Equal(checkerId, record.ApprovedByUserId);
        Assert.Equal(LoanApplicationStatus.DisbursementRecorded, application.Status);
    }

    [Fact]
    public void StandardLoanWorkflowCanBeCompletedByTwoStaffMembers()
    {
        var makerId = Guid.NewGuid();
        var checkerId = Guid.NewGuid();
        var application = CreateSubmittedApplication(makerId);

        application.AssessEligibility(
            LoanEligibilityDecision.Eligible,
            checkerId,
            DateTimeOffset.UtcNow,
            "Eligibility assessed.");
        application.RecordApprovalDecision(
            LoanApprovalDecision.Approved,
            checkerId,
            DateTimeOffset.UtcNow,
            "Application approved.");
        application.RecordSanction(
            200m,
            24,
            application.LoanProductPolicyVersion!,
            checkerId,
            DateTimeOffset.UtcNow,
            "Loan sanctioned.");

        var request = RequestTellerCashDisbursement(application, 150.25m, makerId);
        application.ApproveDisbursementRequest(
            request.Id,
            checkerId,
            DateTimeOffset.UtcNow,
            new DateOnly(2027, 1, 15),
            Guid.NewGuid());
        var schedule = application.RecordRepaymentSchedule(
            [new LoanApplicationRepaymentInstallmentInput(new DateOnly(2027, 2, 15), 150.25m)],
            makerId,
            DateTimeOffset.UtcNow,
            "Principal schedule.");
        var entry = application.RecordRepaymentEntry(
            schedule.Installments.Single().Id,
            1m,
            new DateOnly(2027, 2, 15),
            Guid.NewGuid(),
            checkerId,
            DateTimeOffset.UtcNow,
            "Repayment recorded.");
        var receipt = application.ConfirmRepaymentEntryReceipt(
            entry.Id,
            makerId,
            DateTimeOffset.UtcNow,
            "Receipt confirmed.");

        Assert.Equal(makerId, application.CreatedById);
        Assert.Equal(makerId, application.SubmittedByUserId);
        Assert.Equal(checkerId, application.EligibilityAssessments.Single().ReviewerUserId);
        Assert.Equal(checkerId, application.Approvals.Single().ApproverUserId);
        Assert.Equal(checkerId, application.Sanction!.SanctionedByUserId);
        Assert.Equal(makerId, request.RequestedByUserId);
        Assert.Equal(checkerId, application.DisbursementRecord!.ApprovedByUserId);
        Assert.Equal(makerId, schedule.RecordedByUserId);
        Assert.Equal(checkerId, entry.RecordedByUserId);
        Assert.Equal(makerId, receipt.ConfirmedByUserId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(200.0001)]
    [InlineData(1.23456)]
    public void RequestDisbursement_RejectsInvalidOrExcessiveAmounts(decimal amount)
    {
        var application = CreateSanctionedApplication();

        Assert.Throws<InvalidOperationException>(() =>
            RequestTellerCashDisbursement(application, amount));
        Assert.Equal(LoanApplicationStatus.Sanctioned, application.Status);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void RequestDisbursement_RequiresNotes(string notes)
    {
        var application = CreateSanctionedApplication();

        Assert.Throws<InvalidOperationException>(() =>
            application.RequestDisbursement(
                Guid.NewGuid(), 100m, LoanDisbursementChannel.TellerCash, Guid.NewGuid(),
                Guid.NewGuid(), Guid.NewGuid(), null, null, Guid.NewGuid(),
                DateTimeOffset.UtcNow, notes));
    }

    [Fact]
    public void RejectDisbursementRequest_RequiresSeparateReviewerAndAllowsNewRequest()
    {
        var application = CreateSanctionedApplication();
        var request = RequestTellerCashDisbursement(application, 100m);

        Assert.Throws<InvalidOperationException>(() =>
            application.RejectDisbursementRequest(
                request.Id, request.RequestedByUserId, DateTimeOffset.UtcNow, "Same person."));
        application.RejectDisbursementRequest(
            request.Id, Guid.NewGuid(), DateTimeOffset.UtcNow, "Transfer details need correction.");

        Assert.Equal(LoanDisbursementRequestStatus.Rejected, request.Status);
        Assert.Equal("Transfer details need correction.", request.RejectionReason);
        Assert.Equal(LoanApplicationStatus.Sanctioned, application.Status);
        Assert.Null(application.DisbursementRecord);
        Assert.NotSame(request, RequestTellerCashDisbursement(application, 100m));
    }

    [Fact]
    public void RequestDisbursement_RejectsNotesOverMaximumLength()
    {
        var application = CreateSanctionedApplication();

        Assert.Throws<InvalidOperationException>(() =>
            application.RequestDisbursement(
                Guid.NewGuid(), 100m, LoanDisbursementChannel.TellerCash, Guid.NewGuid(),
                Guid.NewGuid(), Guid.NewGuid(), null, null, Guid.NewGuid(),
                DateTimeOffset.UtcNow, new string('x', 1001)));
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
        Assert.Equal(7, application.Revision);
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
    public void RecordRepaymentSchedule_RequiresDisbursementAndAllowsPriorWorkflowStaff()
    {
        var sanctioned = CreateSanctionedApplication();
        Assert.Throws<InvalidOperationException>(() => sanctioned.RecordRepaymentSchedule(
            [new LoanApplicationRepaymentInstallmentInput(new DateOnly(2027, 1, 15), 150.25m)],
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            "No disbursement entry."));

        var application = CreateDisbursementRecordedApplication();
        var makerId = application.CreatedById!.Value;
        var schedule = application.RecordRepaymentSchedule(
            [new LoanApplicationRepaymentInstallmentInput(new DateOnly(2027, 1, 15), 150.25m)],
            makerId,
            DateTimeOffset.UtcNow,
            "Schedule recorded by an existing workflow participant.");

        Assert.Equal(LoanApplicationStatus.RepaymentScheduleRecorded, application.Status);
        Assert.Equal(makerId, schedule.RecordedByUserId);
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
        Assert.Equal(8, application.Revision);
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
        Assert.Equal(8, application.Revision);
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
        Assert.Equal(9, application.Revision);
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
        Assert.Throws<InvalidOperationException>(() => application.RecordRepaymentEntry(
            installment.Id,
            1m,
            new DateOnly(2027, 1, 15),
            Guid.NewGuid(),
            application.RepaymentSchedule.RecordedByUserId,
            DateTimeOffset.UtcNow,
            "The schedule recorder cannot record a repayment."));
        var existingStaffUserId = application.CreatedById!.Value;
        if (existingStaffUserId == application.RepaymentSchedule.RecordedByUserId)
        {
            existingStaffUserId = application.SubmittedByUserId!.Value;
        }
        var repaymentEntry = application.RecordRepaymentEntry(
            installment.Id,
            1m,
            new DateOnly(2027, 1, 15),
            Guid.NewGuid(),
            existingStaffUserId,
            DateTimeOffset.UtcNow,
            "An existing workflow participant may record a repayment.");
        Assert.Equal(existingStaffUserId, repaymentEntry.RecordedByUserId);
        Assert.Throws<InvalidOperationException>(() => application.RecordRepaymentEntry(
            Guid.NewGuid(),
            1m,
            new DateOnly(2027, 1, 15),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            "Unknown installment."));
        Assert.Equal(LoanApplicationStatus.RepaymentRecorded, application.Status);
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
    public void ConfirmRepaymentEntryReceipt_AllowsPriorActorsButRejectsInvalidEvidence()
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
        var confirmerId = application.CreatedById!.Value;
        if (confirmerId == entry.RecordedByUserId)
        {
            confirmerId = application.SubmittedByUserId!.Value;
        }
        var confirmation = application.ConfirmRepaymentEntryReceipt(
            entry.Id,
            confirmerId,
            DateTimeOffset.UtcNow,
            "Prior workflow staff may confirm the receipt.");
        Assert.Equal(confirmerId, confirmation.ConfirmedByUserId);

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
        Assert.NotNull(entry.ReceiptConfirmation);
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
            application.CreatedById!.Value,
            DateTimeOffset.UtcNow,
            "Request.");

        Assert.Throws<InvalidOperationException>(() => application.RecordRestructuringRequest(
            Guid.Empty,
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            "Missing idempotency key."));
        Assert.Throws<InvalidOperationException>(() => application.RecordRestructuringRequest(
            Guid.NewGuid(),
            Guid.Empty,
            DateTimeOffset.UtcNow,
            "Missing requester."));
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

    [Fact]
    public void RestructuringAssessorCanApproveButRequesterCannot()
    {
        var application = CreateScheduledApplication();
        application.LoanAccount = new LoanAccount
        {
            OrganizationId = application.OrganizationId,
            LoanApplicationId = application.Id,
            CustomerId = application.CustomerId,
            LoanProductId = application.LoanProductId,
            CurrencyCode = application.CurrencyCode,
            AccountReference = "loan-account"
        };
        var requesterId = application.CreatedById!.Value;
        var assessorId = Guid.NewGuid();
        var request = application.RecordRestructuringRequest(
            Guid.NewGuid(),
            requesterId,
            DateTimeOffset.UtcNow,
            "Request a revised repayment schedule.");
        application.AssessRestructuringRequest(
            request.Id,
            assessorId,
            DateTimeOffset.UtcNow,
            "Assessment completed.");

        Assert.Throws<InvalidOperationException>(() => application.ApproveRestructuringRequest(
            request.Id,
            100m,
            24,
            new DateOnly(2027, 3, 15),
            requesterId,
            DateTimeOffset.UtcNow,
            "Requester cannot approve."));

        application.ApproveRestructuringRequest(
            request.Id,
            100m,
            24,
            new DateOnly(2027, 3, 15),
            assessorId,
            DateTimeOffset.UtcNow,
            "Assessor approves the revised schedule.");

        Assert.Equal(LoanApplicationRestructuringStatus.Approved, request.Status);
        Assert.Equal(assessorId, request.Assessment!.AssessedByUserId);
        Assert.Equal(assessorId, request.ApprovedByUserId);
        Assert.Equal(100m, application.LoanAccount.PrincipalOutstanding);
        Assert.True(application.RepaymentSchedule!.PolicyGenerated);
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
        var request = RequestTellerCashDisbursement(application, 150.25m);
        application.ApproveDisbursementRequest(
            request.Id,
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            new DateOnly(2027, 1, 15),
            Guid.NewGuid());
        return application;
    }

    private static LoanApplicationDisbursementRequest RequestTellerCashDisbursement(
        LoanApplication application,
        decimal amount,
        Guid? requesterId = null)
    {
        return application.RequestDisbursement(
            Guid.NewGuid(),
            amount,
            LoanDisbursementChannel.TellerCash,
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            null,
            null,
            requesterId ?? Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            "Payout request.");
    }

    private static LoanApplication CreateSanctionedApplication()
    {
        var application = CreateApprovedApplication();
        application.RecordSanction(
            200m,
            24,
            application.LoanProductPolicyVersion!,
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            "Sanctioned.");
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

    private static LoanApplication CreateSubmittedApplication(Guid? makerAndSubmitter = null)
    {
        var application = new LoanApplication
        {
            OrganizationId = Guid.NewGuid(),
            CreatedById = makerAndSubmitter ?? Guid.NewGuid(),
            LoanProductId = Guid.NewGuid(),
            CustomerId = Guid.NewGuid(),
            RequestedAmount = 250m,
            CurrencyCode = "USD"
        };
        var policy = CompletePolicyFor(application);
        application.AttachPolicyVersion(policy.Id);
        application.LoanProductPolicyVersion = policy;
        application.Submit(makerAndSubmitter ?? Guid.NewGuid(), DateTimeOffset.UtcNow);
        return application;
    }

    private static LoanProductPolicyVersion CompletePolicyFor(LoanApplication application)
    {
        var product = new LoanProduct
        {
            Id = application.LoanProductId,
            OrganizationId = application.OrganizationId,
            AnnualRatePercent = 12m,
            InterestCalculationMethod = LoanInterestCalculationMethod.ReducingBalance,
            MinimumTermMonths = 6,
            MaximumTermMonths = 60,
            RepaymentFrequency = LoanRepaymentFrequency.Monthly,
            GracePeriodDays = 7,
            ProcessingFeePercent = 0m,
            LateFeePercent = 0m,
            RequiresGuarantor = false,
            RequiresCollateral = false
        };
        return LoanProductPolicyVersion.FromProduct(product, DateTimeOffset.UtcNow);
    }
}
