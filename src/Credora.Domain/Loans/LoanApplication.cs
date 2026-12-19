using Credora.Domain.Common;

namespace Credora.Domain.Loans;

public sealed class LoanApplication : OrganizationScopedEntity
{
    public Guid? BranchId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid LoanProductId { get; set; }
    public Guid? LoanProductPolicyVersionId { get; private set; }
    public LoanProductPolicyVersion? LoanProductPolicyVersion { get; set; }
    public string ApplicationNumber { get; set; } = string.Empty;
    public decimal RequestedAmount { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public string? Purpose { get; set; }
    public LoanApplicationStatus Status { get; set; } = LoanApplicationStatus.Draft;
    public DateTimeOffset? SubmittedAt { get; private set; }
    public Guid? SubmittedByUserId { get; private set; }
    public int Revision { get; private set; }
    public ICollection<LoanEligibilityAssessment> EligibilityAssessments { get; } = new List<LoanEligibilityAssessment>();
    public ICollection<LoanApplicationApproval> Approvals { get; } = new List<LoanApplicationApproval>();
    public ICollection<LoanApplicationGuarantor> Guarantors { get; } = new List<LoanApplicationGuarantor>();
    public ICollection<LoanApplicationCollateral> Collateral { get; } = new List<LoanApplicationCollateral>();
    public LoanApplicationSanction? Sanction { get; private set; }
    public ICollection<LoanApplicationDisbursementRequest> DisbursementRequests { get; } =
        new List<LoanApplicationDisbursementRequest>();
    public LoanApplicationDisbursementRecord? DisbursementRecord { get; private set; }
    public LoanAccount? LoanAccount { get; set; }
    public LoanApplicationRepaymentSchedule? RepaymentSchedule { get; private set; }
    public ICollection<LoanApplicationRestructuringRequest> RestructuringRequests { get; } =
        new List<LoanApplicationRestructuringRequest>();
    public ICollection<LoanAccountLifecycleAction> LifecycleActions { get; } =
        new List<LoanAccountLifecycleAction>();
    public ICollection<LoanApplicationRepaymentReversal> RepaymentReversals { get; } =
        new List<LoanApplicationRepaymentReversal>();
    public ICollection<LoanChargeReversal> ChargeReversals { get; } =
        new List<LoanChargeReversal>();

    public void ReviseDraft(
        Guid customerId,
        Guid loanProductId,
        decimal requestedAmount,
        string currencyCode,
        string? purpose,
        Guid? loanProductPolicyVersionId = null)
    {
        EnsureDraft();
        if (customerId == Guid.Empty || loanProductId == Guid.Empty)
        {
            throw new InvalidOperationException("A customer and loan product are required.");
        }
        if (requestedAmount <= 0 ||
            requestedAmount > 99_999_999_999_999.9999m ||
            decimal.Round(requestedAmount, 4) != requestedAmount)
        {
            throw new InvalidOperationException("Requested amount must be positive and have at most four decimal places.");
        }
        if (string.IsNullOrWhiteSpace(currencyCode) || currencyCode.Length != 3)
        {
            throw new InvalidOperationException("A three-character currency code is required.");
        }

        CustomerId = customerId;
        LoanProductId = loanProductId;
        LoanProductPolicyVersionId = loanProductPolicyVersionId;
        RequestedAmount = requestedAmount;
        CurrencyCode = currencyCode;
        Purpose = purpose;
        Revision++;
    }

    public void AttachPolicyVersion(Guid policyVersionId)
    {
        EnsureDraft();
        if (policyVersionId == Guid.Empty)
        {
            throw new InvalidOperationException("A loan product policy version is required.");
        }

        LoanProductPolicyVersionId = policyVersionId;
    }

    public void Submit(Guid submittedByUserId, DateTimeOffset submittedAt)
    {
        EnsureDraft();
        if (submittedByUserId == Guid.Empty)
        {
            throw new InvalidOperationException("A submitting user is required.");
        }

        Status = LoanApplicationStatus.Submitted;
        SubmittedByUserId = submittedByUserId;
        SubmittedAt = submittedAt;
        Revision++;
    }

    public LoanEligibilityAssessment AssessEligibility(
        LoanEligibilityDecision decision,
        Guid reviewerUserId,
        DateTimeOffset assessedAt,
        string? notes)
    {
        if (Status is not (LoanApplicationStatus.Submitted or LoanApplicationStatus.MoreInformationRequired))
        {
            throw new InvalidOperationException("Only a submitted application can be assessed.");
        }
        if (!Enum.IsDefined(decision))
        {
            throw new InvalidOperationException("The eligibility decision is invalid.");
        }
        if (reviewerUserId == Guid.Empty)
        {
            throw new InvalidOperationException("A reviewing user is required.");
        }
        if (reviewerUserId == CreatedById || reviewerUserId == SubmittedByUserId)
        {
            throw new InvalidOperationException("The application creator or submitter cannot assess eligibility.");
        }

        var normalizedNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        if (normalizedNotes is null || normalizedNotes.Length > 1000)
        {
            throw new InvalidOperationException("Assessment notes are required and cannot exceed 1000 characters.");
        }

        var assessment = new LoanEligibilityAssessment
        {
            OrganizationId = OrganizationId,
            LoanApplicationId = Id,
            Decision = decision,
            ReviewerUserId = reviewerUserId,
            AssessedAt = assessedAt,
            Notes = normalizedNotes
        };
        EligibilityAssessments.Add(assessment);
        Status = decision switch
        {
            LoanEligibilityDecision.Eligible => LoanApplicationStatus.Eligible,
            LoanEligibilityDecision.NotEligible => LoanApplicationStatus.Ineligible,
            LoanEligibilityDecision.MoreInformationRequired => LoanApplicationStatus.MoreInformationRequired,
            _ => throw new InvalidOperationException("The eligibility decision is invalid.")
        };
        Revision++;
        return assessment;
    }

    public LoanApplicationApproval RecordApprovalDecision(
        LoanApprovalDecision decision,
        Guid approverUserId,
        DateTimeOffset decidedAt,
        string? notes)
    {
        if (Status != LoanApplicationStatus.Eligible ||
            !EligibilityAssessments.Any(x => x.Decision == LoanEligibilityDecision.Eligible))
        {
            throw new InvalidOperationException("Only an eligible application can receive an approval decision.");
        }
        if (!Enum.IsDefined(decision))
        {
            throw new InvalidOperationException("The approval decision is invalid.");
        }
        if (approverUserId == Guid.Empty)
        {
            throw new InvalidOperationException("An approving user is required.");
        }
        if (approverUserId == CreatedById ||
            approverUserId == SubmittedByUserId ||
            EligibilityAssessments.Any(x => x.ReviewerUserId == approverUserId))
        {
            throw new InvalidOperationException(
                "The application creator, submitter, or eligibility reviewer cannot decide approval.");
        }

        var normalizedNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        if (normalizedNotes is null || normalizedNotes.Length > 1000)
        {
            throw new InvalidOperationException("Approval notes are required and cannot exceed 1000 characters.");
        }

        var approval = new LoanApplicationApproval
        {
            OrganizationId = OrganizationId,
            LoanApplicationId = Id,
            Decision = decision,
            ApproverUserId = approverUserId,
            DecidedAt = decidedAt,
            Notes = normalizedNotes
        };
        Approvals.Add(approval);
        Status = decision switch
        {
            LoanApprovalDecision.Approved => LoanApplicationStatus.Approved,
            LoanApprovalDecision.Declined => LoanApplicationStatus.Declined,
            _ => throw new InvalidOperationException("The approval decision is invalid.")
        };
        Revision++;
        return approval;
    }

    public LoanApplicationGuarantor AddGuarantor(
        Guid guarantorCustomerId,
        string? relationship,
        string? notes)
    {
        EnsureEligibleForSecurityCapture();
        if (guarantorCustomerId == Guid.Empty || guarantorCustomerId == CustomerId)
        {
            throw new InvalidOperationException("A guarantor must be another customer in this organization.");
        }
        if (Guarantors.Any(x => x.GuarantorCustomerId == guarantorCustomerId))
        {
            throw new InvalidOperationException("This customer is already recorded as a guarantor.");
        }

        var normalizedRelationship = string.IsNullOrWhiteSpace(relationship) ? null : relationship.Trim();
        if (normalizedRelationship is null || normalizedRelationship.Length > 100)
        {
            throw new InvalidOperationException("A guarantor relationship is required and cannot exceed 100 characters.");
        }
        var normalizedNotes = NormalizeSecurityNotes(notes);

        var guarantor = new LoanApplicationGuarantor
        {
            OrganizationId = OrganizationId,
            LoanApplicationId = Id,
            GuarantorCustomerId = guarantorCustomerId,
            Relationship = normalizedRelationship,
            Notes = normalizedNotes
        };
        Guarantors.Add(guarantor);
        Revision++;
        return guarantor;
    }

    public LoanApplicationCollateral AddCollateral(
        string? type,
        string? description,
        Guid? ownerCustomerId,
        string? notes)
    {
        EnsureEligibleForSecurityCapture();

        var normalizedType = string.IsNullOrWhiteSpace(type) ? null : type.Trim();
        if (normalizedType is null || normalizedType.Length > 100)
        {
            throw new InvalidOperationException("A collateral type is required and cannot exceed 100 characters.");
        }
        var normalizedDescription = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (normalizedDescription is null || normalizedDescription.Length > 1000)
        {
            throw new InvalidOperationException("A collateral description is required and cannot exceed 1000 characters.");
        }
        if (ownerCustomerId == Guid.Empty)
        {
            throw new InvalidOperationException("A collateral owner must be a customer in this organization.");
        }
        var normalizedNotes = NormalizeSecurityNotes(notes);

        var collateral = new LoanApplicationCollateral
        {
            OrganizationId = OrganizationId,
            LoanApplicationId = Id,
            Type = normalizedType,
            Description = normalizedDescription,
            OwnerCustomerId = ownerCustomerId,
            Notes = normalizedNotes
        };
        Collateral.Add(collateral);
        Revision++;
        return collateral;
    }

    public LoanApplicationSanction RecordSanction(
        decimal sanctionedAmount,
        int termMonths,
        LoanProductPolicyVersion policyVersion,
        Guid sanctionedByUserId,
        DateTimeOffset sanctionedAt,
        string? notes)
    {
        if (Status != LoanApplicationStatus.Approved ||
            !Approvals.Any(x => x.Decision == LoanApprovalDecision.Approved))
        {
            throw new InvalidOperationException("Only an approved application can be sanctioned.");
        }
        if (Sanction is not null)
        {
            throw new InvalidOperationException("This application already has a sanction record.");
        }
        if (policyVersion.Id != LoanProductPolicyVersionId ||
            policyVersion.LoanProductId != LoanProductId ||
            policyVersion.OrganizationId != OrganizationId)
        {
            throw new InvalidOperationException("The sanction must use the application's effective loan product policy.");
        }
        policyVersion.ValidateSanctionTerm(termMonths);
        if (sanctionedAmount <= 0 ||
            sanctionedAmount > RequestedAmount ||
            decimal.Round(sanctionedAmount, 4) != sanctionedAmount)
        {
            throw new InvalidOperationException("Sanctioned amount must be positive, have at most four decimal places, and not exceed the requested amount.");
        }
        if (sanctionedByUserId == Guid.Empty)
        {
            throw new InvalidOperationException("A sanctioning user is required.");
        }
        if (sanctionedByUserId == CreatedById ||
            sanctionedByUserId == SubmittedByUserId ||
            EligibilityAssessments.Any(x => x.ReviewerUserId == sanctionedByUserId) ||
            Approvals.Any(x => x.ApproverUserId == sanctionedByUserId))
        {
            throw new InvalidOperationException(
                "The application creator, submitter, eligibility reviewer, or approver cannot record the sanction.");
        }

        var normalizedNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        if (normalizedNotes is null || normalizedNotes.Length > 1000)
        {
            throw new InvalidOperationException("Sanction notes are required and cannot exceed 1000 characters.");
        }

        var sanction = new LoanApplicationSanction
        {
            OrganizationId = OrganizationId,
            LoanApplicationId = Id,
            SanctionedAmount = sanctionedAmount,
            TermMonths = termMonths,
            CurrencyCode = CurrencyCode,
            SanctionedByUserId = sanctionedByUserId,
            SanctionedAt = sanctionedAt,
            Notes = normalizedNotes
        };
        Sanction = sanction;
        Status = LoanApplicationStatus.Sanctioned;
        Revision++;
        return sanction;
    }

    public LoanApplicationDisbursementRequest RequestDisbursement(
        Guid idempotencyKey,
        decimal amount,
        LoanDisbursementChannel channel,
        Guid loanReceivableAccountId,
        Guid fundingAccountId,
        Guid? tellerSessionId,
        string? bankTransferReference,
        DateOnly? bankTransferDate,
        Guid requestedByUserId,
        DateTimeOffset requestedAt,
        string? notes)
    {
        if (Status != LoanApplicationStatus.Sanctioned || Sanction is null)
        {
            throw new InvalidOperationException("Only a sanctioned application can receive a disbursement request.");
        }
        if (DisbursementRecord is not null)
        {
            throw new InvalidOperationException("This application has already been disbursed.");
        }
        if (idempotencyKey == Guid.Empty)
        {
            throw new InvalidOperationException("A unique disbursement request key is required.");
        }
        if (amount <= 0 ||
            amount > Sanction.SanctionedAmount ||
            decimal.Round(amount, 4) != amount)
        {
            throw new InvalidOperationException("Disbursement amount must be positive, have at most four decimal places, and not exceed the sanctioned amount.");
        }
        if (loanReceivableAccountId == Guid.Empty || fundingAccountId == Guid.Empty)
        {
            throw new InvalidOperationException("Loan receivable and funding accounts are required.");
        }
        if (!Enum.IsDefined(channel))
        {
            throw new InvalidOperationException("Select a valid disbursement channel.");
        }
        if (channel == LoanDisbursementChannel.TellerCash &&
            (!tellerSessionId.HasValue || tellerSessionId == Guid.Empty ||
             bankTransferReference is not null || bankTransferDate.HasValue))
        {
            throw new InvalidOperationException("Teller cash disbursements require a teller session and cannot include bank transfer details.");
        }
        if (channel == LoanDisbursementChannel.BankTransfer &&
            (tellerSessionId.HasValue ||
             string.IsNullOrWhiteSpace(bankTransferReference) ||
             bankTransferReference.Trim().Length > 200 ||
             !bankTransferDate.HasValue ||
             bankTransferDate.Value == default))
        {
            throw new InvalidOperationException("Bank transfers require a transfer reference and date, and cannot include a teller session.");
        }
        var existingRequest = DisbursementRequests.SingleOrDefault(x => x.IdempotencyKey == idempotencyKey);
        var normalizedNotes = NormalizeRequiredLoanNotes(notes, "Disbursement notes");
        var normalizedBankReference = string.IsNullOrWhiteSpace(bankTransferReference)
            ? null
            : bankTransferReference.Trim();
        if (existingRequest is not null)
        {
            if (existingRequest.RequestedByUserId == requestedByUserId &&
                existingRequest.Amount == amount &&
                existingRequest.Channel == channel &&
                existingRequest.LoanReceivableAccountId == loanReceivableAccountId &&
                existingRequest.FundingAccountId == fundingAccountId &&
                existingRequest.TellerSessionId == tellerSessionId &&
                existingRequest.BankTransferReference == normalizedBankReference &&
                existingRequest.BankTransferDate == bankTransferDate &&
                existingRequest.Notes == normalizedNotes)
            {
                return existingRequest;
            }
            throw new InvalidOperationException("This disbursement request key was already used with different details.");
        }
        if (DisbursementRequests.Any(x => x.Status == LoanDisbursementRequestStatus.Pending))
        {
            throw new InvalidOperationException("Resolve the pending disbursement request before creating another.");
        }
        EnsureDifferentFromPriorLoanActors(requestedByUserId, "request a disbursement");

        var request = new LoanApplicationDisbursementRequest
        {
            OrganizationId = OrganizationId,
            LoanApplicationId = Id,
            IdempotencyKey = idempotencyKey,
            Amount = amount,
            CurrencyCode = Sanction.CurrencyCode,
            Channel = channel,
            LoanReceivableAccountId = loanReceivableAccountId,
            FundingAccountId = fundingAccountId,
            TellerSessionId = tellerSessionId,
            BankTransferReference = normalizedBankReference,
            BankTransferDate = bankTransferDate,
            RequestedByUserId = requestedByUserId,
            RequestedAt = requestedAt,
            Notes = normalizedNotes
        };
        DisbursementRequests.Add(request);
        Revision++;
        return request;
    }

    public LoanApplicationDisbursementRecord ApproveDisbursementRequest(
        Guid requestId,
        Guid approverUserId,
        DateTimeOffset approvedAt,
        DateOnly transactionDate,
        Guid journalPostingId)
    {
        if (Status != LoanApplicationStatus.Sanctioned || Sanction is null)
        {
            throw new InvalidOperationException("Only a sanctioned application can be disbursed.");
        }
        if (DisbursementRecord is not null)
        {
            throw new InvalidOperationException("This application has already been disbursed.");
        }
        var request = DisbursementRequests.SingleOrDefault(x => x.Id == requestId);
        if (request is null || request.Status != LoanDisbursementRequestStatus.Pending)
        {
            throw new InvalidOperationException("Select a pending disbursement request from this application.");
        }
        EnsureDifferentFromPriorLoanActors(approverUserId, "approve a disbursement");
        if (request.RequestedByUserId == approverUserId)
        {
            throw new InvalidOperationException("The staff member who requested the disbursement cannot approve it.");
        }
        if (transactionDate == default || journalPostingId == Guid.Empty)
        {
            throw new InvalidOperationException("A transaction date and journal posting are required.");
        }

        request.Approve(approverUserId, approvedAt, journalPostingId);
        var record = new LoanApplicationDisbursementRecord
        {
            OrganizationId = OrganizationId,
            LoanApplicationId = Id,
            DisbursementRequestId = request.Id,
            Amount = request.Amount,
            CurrencyCode = request.CurrencyCode,
            Channel = request.Channel,
            LoanReceivableAccountId = request.LoanReceivableAccountId,
            FundingAccountId = request.FundingAccountId,
            TellerSessionId = request.TellerSessionId,
            BankTransferReference = request.BankTransferReference,
            TransactionDate = transactionDate,
            RecordedByUserId = request.RequestedByUserId,
            RecordedAt = request.RequestedAt,
            ApprovedByUserId = approverUserId,
            ApprovedAt = approvedAt,
            JournalPostingId = journalPostingId,
            Notes = request.Notes
        };
        DisbursementRecord = record;
        Status = LoanApplicationStatus.DisbursementRecorded;
        Revision++;
        return record;
    }

    public void RejectDisbursementRequest(Guid requestId, Guid reviewerUserId, DateTimeOffset rejectedAt, string reason)
    {
        if (Status != LoanApplicationStatus.Sanctioned || DisbursementRecord is not null)
        {
            throw new InvalidOperationException("Only a sanctioned, undisbursed application can reject a disbursement request.");
        }
        var request = DisbursementRequests.SingleOrDefault(x => x.Id == requestId);
        if (request is null || request.Status != LoanDisbursementRequestStatus.Pending)
        {
            throw new InvalidOperationException("Select a pending disbursement request from this application.");
        }
        EnsureDifferentFromPriorLoanActors(reviewerUserId, "reject a disbursement");
        request.Reject(reviewerUserId, rejectedAt, reason);
        Revision++;
    }

    public LoanApplicationRepaymentSchedule RecordRepaymentSchedule(
        IReadOnlyList<LoanApplicationRepaymentInstallmentInput> installments,
        Guid recordedByUserId,
        DateTimeOffset recordedAt,
        string? notes)
    {
        if (Status != LoanApplicationStatus.DisbursementRecorded || DisbursementRecord is null)
        {
            throw new InvalidOperationException("A principal schedule can only be recorded after a disbursement entry.");
        }
        if (RepaymentSchedule is not null)
        {
            throw new InvalidOperationException("This application already has a repayment schedule.");
        }
        if (installments.Count == 0)
        {
            throw new InvalidOperationException("At least one installment is required.");
        }
        if (recordedByUserId == Guid.Empty)
        {
            throw new InvalidOperationException("A recording user is required.");
        }
        if (recordedByUserId == CreatedById ||
            recordedByUserId == SubmittedByUserId ||
            EligibilityAssessments.Any(x => x.ReviewerUserId == recordedByUserId) ||
            Approvals.Any(x => x.ApproverUserId == recordedByUserId) ||
            Sanction?.SanctionedByUserId == recordedByUserId ||
            DisbursementRecord.RecordedByUserId == recordedByUserId)
        {
            throw new InvalidOperationException(
                "The application creator, submitter, eligibility reviewer, approver, sanctioner, or disbursement recorder cannot record the schedule.");
        }

        var normalizedNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        if (normalizedNotes is null || normalizedNotes.Length > 1000)
        {
            throw new InvalidOperationException("Schedule notes are required and cannot exceed 1000 characters.");
        }

        var total = 0m;
        DateOnly? previousDueDate = null;
        for (var index = 0; index < installments.Count; index++)
        {
            var installment = installments[index];
            if (installment.PrincipalAmount <= 0 ||
                installment.PrincipalAmount > DisbursementRecord.Amount ||
                decimal.Round(installment.PrincipalAmount, 4) != installment.PrincipalAmount)
            {
                throw new InvalidOperationException("Each installment amount must be positive and have at most four decimal places.");
            }
            if (installment.DueDate == default)
            {
                throw new InvalidOperationException("An installment due date is required.");
            }
            if (previousDueDate.HasValue && installment.DueDate <= previousDueDate.Value)
            {
                throw new InvalidOperationException("Installment due dates must be in chronological order and cannot repeat.");
            }

            if (installment.PrincipalAmount > DisbursementRecord.Amount - total)
            {
                throw new InvalidOperationException("Installment amounts cannot exceed the recorded disbursement amount.");
            }
            total += installment.PrincipalAmount;
            previousDueDate = installment.DueDate;
        }
        if (total != DisbursementRecord.Amount)
        {
            throw new InvalidOperationException("Installment amounts must total the recorded disbursement amount.");
        }

        var schedule = new LoanApplicationRepaymentSchedule
        {
            OrganizationId = OrganizationId,
            LoanApplicationId = Id,
            TotalPrincipal = total,
            TotalInterest = 0m,
            GracePeriodDays = LoanProductPolicyVersion?.GracePeriodDays ?? 0,
            LateFeePercent = LoanProductPolicyVersion?.LateFeePercent,
            CurrencyCode = DisbursementRecord.CurrencyCode,
            RecordedByUserId = recordedByUserId,
            RecordedAt = recordedAt,
            Notes = normalizedNotes
        };
        for (var index = 0; index < installments.Count; index++)
        {
            var installment = installments[index];
            schedule.Installments.Add(new LoanApplicationRepaymentInstallment
            {
                OrganizationId = OrganizationId,
                InstallmentNumber = index + 1,
                DueDate = installment.DueDate,
                PrincipalAmount = installment.PrincipalAmount,
                InterestAmount = 0m
            });
        }

        RepaymentSchedule = schedule;
        Status = LoanApplicationStatus.RepaymentScheduleRecorded;
        Revision++;
        return schedule;
    }

    public LoanApplicationRepaymentSchedule GeneratePolicyBasedRepaymentSchedule(
        LoanProductPolicyVersion policyVersion,
        Guid recordedByUserId,
        DateTimeOffset recordedAt)
    {
        if (Status != LoanApplicationStatus.DisbursementRecorded ||
            DisbursementRecord?.TransactionDate is not { } disbursementDate ||
            Sanction?.TermMonths is not { } termMonths)
        {
            throw new InvalidOperationException(
                "A sanctioned term and posted disbursement are required to generate a repayment schedule.");
        }
        if (RepaymentSchedule is not null)
        {
            throw new InvalidOperationException("This application already has a repayment schedule.");
        }
        if (policyVersion.Id != LoanProductPolicyVersionId ||
            policyVersion.LoanProductId != LoanProductId ||
            policyVersion.OrganizationId != OrganizationId)
        {
            throw new InvalidOperationException(
                "The schedule must use the application's effective loan product policy.");
        }
        if (recordedByUserId == Guid.Empty)
        {
            throw new InvalidOperationException("A schedule recorder is required.");
        }

        var calculation = LoanAmortizationCalculator.Calculate(
            DisbursementRecord.Amount,
            termMonths,
            policyVersion,
            disbursementDate);
        var schedule = new LoanApplicationRepaymentSchedule
        {
            OrganizationId = OrganizationId,
            LoanApplicationId = Id,
            TotalPrincipal = calculation.TotalPrincipal,
            TotalInterest = calculation.TotalInterest,
            TermMonths = termMonths,
            GracePeriodDays = policyVersion.GracePeriodDays!.Value,
            LateFeePercent = policyVersion.LateFeePercent,
            InterestCalculationMethod = policyVersion.InterestCalculationMethod,
            RepaymentFrequency = policyVersion.RepaymentFrequency,
            PolicyGenerated = true,
            CurrencyCode = DisbursementRecord.CurrencyCode,
            RecordedByUserId = recordedByUserId,
            RecordedAt = recordedAt,
            Notes = "Generated from the sanctioned term and effective loan product policy."
        };
        foreach (var installment in calculation.Installments)
        {
            schedule.Installments.Add(new LoanApplicationRepaymentInstallment
            {
                OrganizationId = OrganizationId,
                InstallmentNumber = installment.InstallmentNumber,
                DueDate = installment.DueDate,
                PrincipalAmount = installment.PrincipalAmount,
                InterestAmount = installment.InterestAmount
            });
        }

        RepaymentSchedule = schedule;
        Status = LoanApplicationStatus.RepaymentScheduleRecorded;
        Revision++;
        return schedule;
    }

    public LoanApplicationRepaymentEntry RecordRepaymentEntry(
        Guid installmentId,
        decimal amount,
        DateOnly paymentDate,
        Guid idempotencyKey,
        Guid recordedByUserId,
        DateTimeOffset recordedAt,
        string? notes,
        LoanRepaymentChannel channel = LoanRepaymentChannel.BankTransfer,
        Guid? fundingAccountId = null,
        Guid? tellerSessionId = null,
        string? bankTransferReference = null)
    {
        if (Status is not (LoanApplicationStatus.RepaymentScheduleRecorded or LoanApplicationStatus.RepaymentRecorded) ||
            RepaymentSchedule is null)
        {
            throw new InvalidOperationException("Repayment entries can only be recorded against a scheduled application.");
        }

        var installment = RepaymentSchedule.Installments.SingleOrDefault(x => x.Id == installmentId);
        if (installment is null)
        {
            throw new InvalidOperationException("Select an installment from this application's repayment schedule.");
        }
        if (idempotencyKey == Guid.Empty)
        {
            throw new InvalidOperationException("A unique repayment request key is required.");
        }
        if (paymentDate == default)
        {
            throw new InvalidOperationException("A repayment date is required.");
        }
        if (amount <= 0 ||
            amount > installment.ScheduledAmount ||
            decimal.Round(amount, 4) != amount)
        {
            throw new InvalidOperationException("Repayment amount must be positive and have at most four decimal places.");
        }
        var normalizedNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        if (normalizedNotes is null || normalizedNotes.Length > 1000)
        {
            throw new InvalidOperationException("Repayment notes are required and cannot exceed 1000 characters.");
        }

        var existingEntry = RepaymentSchedule.Installments
            .SelectMany(x => x.RepaymentEntries)
            .SingleOrDefault(x => x.IdempotencyKey == idempotencyKey);
        if (existingEntry is not null)
        {
            if (existingEntry.InstallmentId == installmentId &&
                existingEntry.Amount == amount &&
                existingEntry.PaymentDate == paymentDate &&
                existingEntry.Notes == normalizedNotes)
            {
                return existingEntry;
            }
            throw new InvalidOperationException("This repayment request key was already used with different details.");
        }

        var outstandingAmount = installment.ScheduledAmount -
            installment.RepaymentEntries.Sum(x => x.Amount);
        if (amount > outstandingAmount)
        {
            throw new InvalidOperationException("Repayment amount cannot exceed the installment's remaining scheduled amount.");
        }
        if (recordedByUserId == Guid.Empty)
        {
            throw new InvalidOperationException("A recording user is required.");
        }
        if (recordedByUserId == CreatedById ||
            recordedByUserId == SubmittedByUserId ||
            EligibilityAssessments.Any(x => x.ReviewerUserId == recordedByUserId) ||
            Approvals.Any(x => x.ApproverUserId == recordedByUserId) ||
            Sanction?.SanctionedByUserId == recordedByUserId ||
            DisbursementRecord?.RecordedByUserId == recordedByUserId ||
            DisbursementRecord?.ApprovedByUserId == recordedByUserId ||
            DisbursementRequests.Any(x =>
                x.RequestedByUserId == recordedByUserId || x.ResolvedByUserId == recordedByUserId) ||
            RepaymentSchedule.RecordedByUserId == recordedByUserId)
        {
            throw new InvalidOperationException(
                "The application creator, submitter, eligibility reviewer, approver, sanctioner, disbursement recorder, or schedule recorder cannot record a repayment.");
        }

        var entry = new LoanApplicationRepaymentEntry
        {
            OrganizationId = OrganizationId,
            LoanApplicationId = Id,
            InstallmentId = installment.Id,
            IdempotencyKey = idempotencyKey,
            Amount = amount,
            PaymentDate = paymentDate,
            RecordedByUserId = recordedByUserId,
            RecordedAt = recordedAt,
            Channel = channel,
            FundingAccountId = fundingAccountId,
            TellerSessionId = channel == LoanRepaymentChannel.TellerCash ? tellerSessionId : null,
            BankTransferReference = channel == LoanRepaymentChannel.BankTransfer
                ? (string.IsNullOrWhiteSpace(bankTransferReference) ? null : bankTransferReference.Trim())
                : null,
            Notes = normalizedNotes
        };
        installment.RepaymentEntries.Add(entry);
        Status = LoanApplicationStatus.RepaymentRecorded;
        Revision++;
        return entry;
    }

    public LoanApplicationRepaymentReceiptConfirmation ConfirmRepaymentEntryReceipt(
        Guid repaymentEntryId,
        Guid confirmedByUserId,
        DateTimeOffset confirmedAt,
        string? evidenceNotes)
    {
        if (Status is not (LoanApplicationStatus.RepaymentScheduleRecorded or LoanApplicationStatus.RepaymentRecorded) ||
            RepaymentSchedule is null)
        {
            throw new InvalidOperationException("Receipt confirmations require a recorded repayment schedule.");
        }

        var entry = RepaymentSchedule.Installments
            .SelectMany(x => x.RepaymentEntries)
            .SingleOrDefault(x => x.Id == repaymentEntryId);
        if (entry is null)
        {
            throw new InvalidOperationException("Select a repayment entry from this application's schedule.");
        }

        var normalizedNotes = string.IsNullOrWhiteSpace(evidenceNotes) ? null : evidenceNotes.Trim();
        if (normalizedNotes is null || normalizedNotes.Length > 1000)
        {
            throw new InvalidOperationException("Receipt evidence notes are required and cannot exceed 1000 characters.");
        }
        if (confirmedByUserId == Guid.Empty)
        {
            throw new InvalidOperationException("A confirming user is required.");
        }

        if (entry.ReceiptConfirmation is { } existingConfirmation)
        {
            if (existingConfirmation.ConfirmedByUserId == confirmedByUserId &&
                existingConfirmation.EvidenceNotes == normalizedNotes)
            {
                return existingConfirmation;
            }

            throw new InvalidOperationException("This repayment entry already has a receipt confirmation.");
        }

        if (confirmedByUserId == CreatedById ||
            confirmedByUserId == SubmittedByUserId ||
            EligibilityAssessments.Any(x => x.ReviewerUserId == confirmedByUserId) ||
            Approvals.Any(x => x.ApproverUserId == confirmedByUserId) ||
            Sanction?.SanctionedByUserId == confirmedByUserId ||
            DisbursementRecord?.RecordedByUserId == confirmedByUserId ||
            RepaymentSchedule.RecordedByUserId == confirmedByUserId ||
            entry.RecordedByUserId == confirmedByUserId)
        {
            throw new InvalidOperationException(
                "The application creator, submitter, eligibility reviewer, approver, sanctioner, disbursement recorder, schedule recorder, or repayment-entry recorder cannot confirm this receipt.");
        }

        var confirmation = new LoanApplicationRepaymentReceiptConfirmation
        {
            OrganizationId = OrganizationId,
            RepaymentEntryId = entry.Id,
            ConfirmedByUserId = confirmedByUserId,
            ConfirmedAt = confirmedAt,
            EvidenceNotes = normalizedNotes
        };
        entry.ReceiptConfirmation = confirmation;
        Revision++;
        return confirmation;
    }

    public LoanApplicationRepaymentReversal RecordRepaymentReversal(
        Guid repaymentEntryId,
        Guid idempotencyKey,
        DateOnly reversalDate,
        Guid requestedByUserId,
        DateTimeOffset requestedAt,
        string? reason)
    {
        if (RepaymentSchedule is null)
        {
            throw new InvalidOperationException("A repayment schedule is required.");
        }
        var entry = RepaymentSchedule.Installments
            .SelectMany(x => x.RepaymentEntries)
            .SingleOrDefault(x => x.Id == repaymentEntryId);
        if (entry is null)
        {
            throw new InvalidOperationException("Select a repayment entry from this application's schedule.");
        }
        if (entry.ReceiptConfirmation is null)
        {
            throw new InvalidOperationException("Only confirmed repayment receipts can be reversed.");
        }
        if (entry.IsReversed)
        {
            throw new InvalidOperationException("This repayment has already been reversed.");
        }
        if (idempotencyKey == Guid.Empty)
        {
            throw new InvalidOperationException("A unique reversal key is required.");
        }
        if (reversalDate == default)
        {
            throw new InvalidOperationException("A reversal date is required.");
        }
        var normalizedReason = NormalizeRequiredLoanNotes(reason, "Repayment reversal reason");
        var existing = RepaymentReversals.SingleOrDefault(x => x.IdempotencyKey == idempotencyKey);
        if (existing is not null)
        {
            if (existing.RepaymentEntryId == repaymentEntryId &&
                existing.ReversalDate == reversalDate &&
                existing.RequestedByUserId == requestedByUserId &&
                existing.Reason == normalizedReason)
            {
                return existing;
            }
            throw new InvalidOperationException("This reversal key was already used with different details.");
        }
        if (requestedByUserId == Guid.Empty ||
            requestedByUserId == entry.RecordedByUserId ||
            requestedByUserId == entry.ReceiptConfirmation.ConfirmedByUserId)
        {
            throw new InvalidOperationException(
                "The reversal requester must be separate from the repayment recorder and receipt confirmer.");
        }

        var reversal = new LoanApplicationRepaymentReversal
        {
            OrganizationId = OrganizationId,
            LoanApplicationId = Id,
            RepaymentEntryId = repaymentEntryId,
            IdempotencyKey = idempotencyKey,
            Amount = entry.Amount,
            ReversalDate = reversalDate,
            Reason = normalizedReason,
            RequestedByUserId = requestedByUserId,
            RequestedAt = requestedAt
        };
        RepaymentReversals.Add(reversal);
        Revision++;
        return reversal;
    }

    public LoanApplicationRepaymentReversal ApproveRepaymentReversal(
        Guid reversalId,
        Guid approvedByUserId,
        DateTimeOffset approvedAt,
        string? approvalNotes)
    {
        var reversal = RepaymentReversals.SingleOrDefault(x => x.Id == reversalId);
        if (reversal is null)
        {
            throw new InvalidOperationException("Select a repayment reversal from this application's history.");
        }
        if (reversal.Status != LoanApplicationRepaymentReversalStatus.Pending)
        {
            throw new InvalidOperationException("This repayment reversal is already resolved.");
        }
        if (approvedByUserId == Guid.Empty ||
            approvedByUserId == reversal.RequestedByUserId)
        {
            throw new InvalidOperationException("The reversal approver must be separate from the requester.");
        }
        EnsureDifferentFromPriorLoanActors(approvedByUserId, "approve a repayment reversal");

        var entry = RepaymentSchedule?.Installments
            .SelectMany(x => x.RepaymentEntries)
            .SingleOrDefault(x => x.Id == reversal.RepaymentEntryId);
        if (entry is null || entry.ReceiptConfirmation is null || entry.IsReversed)
        {
            throw new InvalidOperationException("The confirmed repayment can no longer be reversed.");
        }
        reversal.Status = LoanApplicationRepaymentReversalStatus.Approved;
        reversal.ApprovedByUserId = approvedByUserId;
        reversal.ApprovedAt = approvedAt;
        reversal.ApprovalNotes = NormalizeRequiredLoanNotes(
            approvalNotes,
            "Repayment reversal approval notes");
        Revision++;
        return reversal;
    }

    public LoanChargeReversal RecordChargeReversal(
        Guid installmentId,
        Guid idempotencyKey,
        DateOnly reversalDate,
        Guid requestedByUserId,
        DateTimeOffset requestedAt,
        string? reason)
    {
        if (LoanAccount is null)
        {
            throw new InvalidOperationException("A loan account is required.");
        }
        if (RepaymentSchedule is null)
        {
            throw new InvalidOperationException("A repayment schedule is required.");
        }
        var installment = RepaymentSchedule.Installments
            .SingleOrDefault(x => x.Id == installmentId);
        if (installment is null)
        {
            throw new InvalidOperationException("Select an installment from this application's schedule.");
        }
        if (installment.LateFeeAmount <= 0)
        {
            throw new InvalidOperationException("The installment has no reversible late fee.");
        }
        if (idempotencyKey == Guid.Empty)
        {
            throw new InvalidOperationException("A unique charge reversal key is required.");
        }
        if (reversalDate == default)
        {
            throw new InvalidOperationException("A reversal date is required.");
        }
        var normalizedReason = NormalizeRequiredLoanNotes(reason, "Charge reversal reason");
        var existing = ChargeReversals.SingleOrDefault(x => x.IdempotencyKey == idempotencyKey);
        if (existing is not null)
        {
            if (existing.RepaymentInstallmentId == installmentId &&
                existing.ReversalDate == reversalDate &&
                existing.RequestedByUserId == requestedByUserId &&
                existing.Reason == normalizedReason)
            {
                return existing;
            }
            throw new InvalidOperationException("This charge reversal key was already used with different details.");
        }
        if (requestedByUserId == Guid.Empty)
        {
            throw new InvalidOperationException("A reversal requester is required.");
        }
        var reversal = new LoanChargeReversal
        {
            OrganizationId = OrganizationId,
            LoanApplicationId = Id,
            LoanAccountId = LoanAccount.Id,
            RepaymentInstallmentId = installmentId,
            IdempotencyKey = idempotencyKey,
            Amount = installment.LateFeeAmount,
            ReversalDate = reversalDate,
            Reason = normalizedReason,
            RequestedByUserId = requestedByUserId,
            RequestedAt = requestedAt
        };
        ChargeReversals.Add(reversal);
        Revision++;
        return reversal;
    }

    public LoanChargeReversal ApproveChargeReversal(
        Guid reversalId,
        Guid approvedByUserId,
        DateTimeOffset approvedAt,
        string? approvalNotes)
    {
        var reversal = ChargeReversals.SingleOrDefault(x => x.Id == reversalId);
        if (reversal is null)
        {
            throw new InvalidOperationException("Select a charge reversal from this application.");
        }
        if (reversal.Status != LoanChargeReversalStatus.Pending)
        {
            throw new InvalidOperationException("This charge reversal is already resolved.");
        }
        if (approvedByUserId == Guid.Empty ||
            approvedByUserId == reversal.RequestedByUserId)
        {
            throw new InvalidOperationException("The charge reversal approver must be separate from the requester.");
        }
        EnsureDifferentFromPriorLoanActors(approvedByUserId, "approve a charge reversal");

        reversal.Status = LoanChargeReversalStatus.Approved;
        reversal.ApprovedByUserId = approvedByUserId;
        reversal.ApprovedAt = approvedAt;
        reversal.ApprovalNotes = NormalizeRequiredLoanNotes(
            approvalNotes,
            "Charge reversal approval notes");
        Revision++;
        return reversal;
    }

    public LoanApplicationRestructuringRequest RecordRestructuringRequest(
        Guid idempotencyKey,
        Guid requestedByUserId,
        DateTimeOffset requestedAt,
        string? requestNotes)
    {
        EnsureRepaymentScheduleExists();
        var normalizedNotes = NormalizeRequiredLoanNotes(requestNotes, "Restructuring request notes");
        if (idempotencyKey == Guid.Empty)
        {
            throw new InvalidOperationException("A unique restructuring request key is required.");
        }

        var existingRequest = RestructuringRequests.SingleOrDefault(x => x.IdempotencyKey == idempotencyKey);
        if (existingRequest is not null)
        {
            if (existingRequest.RequestedByUserId == requestedByUserId &&
                existingRequest.RequestNotes == normalizedNotes)
            {
                return existingRequest;
            }

            throw new InvalidOperationException("This restructuring request key was already used with different details.");
        }
        EnsureDifferentFromPriorLoanActors(requestedByUserId, "record a restructuring request");

        var request = new LoanApplicationRestructuringRequest
        {
            OrganizationId = OrganizationId,
            LoanApplicationId = Id,
            IdempotencyKey = idempotencyKey,
            RequestedByUserId = requestedByUserId,
            RequestedAt = requestedAt,
            RequestNotes = normalizedNotes
        };
        RestructuringRequests.Add(request);
        Revision++;
        return request;
    }

    public LoanApplicationRestructuringAssessment AssessRestructuringRequest(
        Guid restructuringRequestId,
        Guid assessedByUserId,
        DateTimeOffset assessedAt,
        string? assessmentNotes)
    {
        EnsureRepaymentScheduleExists();
        var request = RestructuringRequests.SingleOrDefault(x => x.Id == restructuringRequestId);
        if (request is null)
        {
            throw new InvalidOperationException("Select a restructuring request from this application's history.");
        }

        var normalizedNotes = NormalizeRequiredLoanNotes(assessmentNotes, "Restructuring assessment notes");
        if (assessedByUserId == Guid.Empty)
        {
            throw new InvalidOperationException("An assessing user is required.");
        }
        if (request.Assessment is { } existingAssessment)
        {
            if (existingAssessment.AssessedByUserId == assessedByUserId &&
                existingAssessment.AssessmentNotes == normalizedNotes)
            {
                return existingAssessment;
            }

            throw new InvalidOperationException("This restructuring request has already been assessed.");
        }
        if (assessedByUserId == request.RequestedByUserId)
        {
            throw new InvalidOperationException("The staff member who recorded the request cannot assess it.");
        }
        EnsureDifferentFromPriorLoanActors(assessedByUserId, "assess a restructuring request");

        var assessment = new LoanApplicationRestructuringAssessment
        {
            OrganizationId = OrganizationId,
            RestructuringRequestId = request.Id,
            AssessedByUserId = assessedByUserId,
            AssessedAt = assessedAt,
            AssessmentNotes = normalizedNotes
        };
        request.Assessment = assessment;
        Revision++;
        return assessment;
    }

    public LoanAccountLifecycleAction RecordLifecycleAction(
        LoanAccountLifecycleActionType type,
        decimal amount,
        DateOnly effectiveDate,
        Guid? fundingAccountId,
        Guid idempotencyKey,
        Guid requestedByUserId,
        DateTimeOffset requestedAt,
        string? notes)
    {
        if (LoanAccount is null || LoanAccount.Status != LoanAccountStatus.Active)
        {
            throw new InvalidOperationException("Lifecycle actions require an active loan account.");
        }
        if (effectiveDate == default)
        {
            throw new InvalidOperationException("An effective date is required.");
        }
        if (idempotencyKey == Guid.Empty)
        {
            throw new InvalidOperationException("A unique lifecycle action key is required.");
        }
        if (amount <= 0 || decimal.Round(amount, 4) != amount)
        {
            throw new InvalidOperationException("Lifecycle action amount must be positive and have at most four decimal places.");
        }
        var normalizedNotes = NormalizeRequiredLoanNotes(notes, "Lifecycle action notes");
        if (type == LoanAccountLifecycleActionType.Recovery ||
            type == LoanAccountLifecycleActionType.Payoff ||
            type == LoanAccountLifecycleActionType.Settlement)
        {
            if (!fundingAccountId.HasValue)
            {
                throw new InvalidOperationException("A funding account is required for recovery, payoff, or settlement.");
            }
        }
        if (type == LoanAccountLifecycleActionType.Payoff &&
            amount != LoanAccount.TotalOutstanding)
        {
            throw new InvalidOperationException("A payoff request must equal the complete outstanding balance.");
        }
        var waivedAmount = 0m;
        if (type == LoanAccountLifecycleActionType.Settlement)
        {
            if (amount >= LoanAccount.TotalOutstanding)
            {
                throw new InvalidOperationException("A settlement amount must be less than the complete outstanding balance.");
            }
            waivedAmount = decimal.Round(LoanAccount.TotalOutstanding - amount, 4);
        }
        if (type == LoanAccountLifecycleActionType.Recovery &&
            amount > LoanAccount.TotalOutstanding)
        {
            throw new InvalidOperationException("Recovery cannot exceed the complete outstanding balance.");
        }
        if (type == LoanAccountLifecycleActionType.WriteOff &&
            amount != LoanAccount.TotalOutstanding)
        {
            throw new InvalidOperationException("A write-off request must equal the complete outstanding balance.");
        }

        var existing = LifecycleActions.SingleOrDefault(x => x.IdempotencyKey == idempotencyKey);
        if (existing is not null)
        {
            if (existing.Type == type &&
                existing.Amount == amount &&
                existing.EffectiveDate == effectiveDate &&
                existing.FundingAccountId == fundingAccountId &&
                existing.RequestedByUserId == requestedByUserId &&
                existing.Notes == normalizedNotes)
            {
                return existing;
            }
            throw new InvalidOperationException("This lifecycle action key was already used with different details.");
        }

        if (requestedByUserId == Guid.Empty)
        {
            throw new InvalidOperationException("A recording user is required.");
        }
        var action = new LoanAccountLifecycleAction
        {
            OrganizationId = OrganizationId,
            LoanApplicationId = Id,
            LoanAccountId = LoanAccount.Id,
            IdempotencyKey = idempotencyKey,
            Type = type,
            Amount = amount,
            EffectiveDate = effectiveDate,
            FundingAccountId = fundingAccountId,
            WaivedAmount = type == LoanAccountLifecycleActionType.Settlement
                ? waivedAmount
                : 0m,
            Notes = normalizedNotes,
            RequestedByUserId = requestedByUserId,
            RequestedAt = requestedAt
        };
        LifecycleActions.Add(action);
        Revision++;
        return action;
    }

    public void ApproveLifecycleAction(
        Guid actionId,
        Guid approvedByUserId,
        DateTimeOffset approvedAt,
        string? approvalNotes)
    {
        if (LoanAccount is null)
        {
            throw new InvalidOperationException("A loan account is required.");
        }
        var action = LifecycleActions.SingleOrDefault(x => x.Id == actionId);
        if (action is null)
        {
            throw new InvalidOperationException("Select a lifecycle action from this application.");
        }
        if (action.Status != LoanAccountLifecycleActionStatus.Pending)
        {
            throw new InvalidOperationException("This lifecycle action is already resolved.");
        }
        if (approvedByUserId == Guid.Empty ||
            approvedByUserId == action.RequestedByUserId)
        {
            throw new InvalidOperationException("The approver must be separate from the requester.");
        }
        EnsureDifferentFromPriorLoanActors(approvedByUserId, "approve a lifecycle action");
        var normalizedNotes = NormalizeRequiredLoanNotes(
            approvalNotes,
            "Lifecycle action approval notes");
        action.ApprovedByUserId = approvedByUserId;
        action.ApprovedAt = approvedAt;
        action.ApprovalNotes = normalizedNotes;
        Revision++;
    }

    public void RejectLifecycleAction(
        Guid actionId,
        Guid rejectedByUserId,
        DateTimeOffset rejectedAt,
        string? rejectionReason)
    {
        var action = LifecycleActions.SingleOrDefault(x => x.Id == actionId);
        if (action is null)
        {
            throw new InvalidOperationException("Select a lifecycle action from this application.");
        }
        if (action.Status != LoanAccountLifecycleActionStatus.Pending)
        {
            throw new InvalidOperationException("This lifecycle action is already resolved.");
        }
        if (rejectedByUserId == Guid.Empty ||
            rejectedByUserId == action.RequestedByUserId)
        {
            throw new InvalidOperationException("The rejector must be separate from the requester.");
        }
        EnsureDifferentFromPriorLoanActors(rejectedByUserId, "reject a lifecycle action");
        action.Status = LoanAccountLifecycleActionStatus.Rejected;
        action.RejectedByUserId = rejectedByUserId;
        action.RejectedAt = rejectedAt;
        action.RejectionReason = NormalizeRequiredLoanNotes(
            rejectionReason,
            "Lifecycle action rejection reason");
        Revision++;
    }

    public void ApproveRestructuringRequest(
        Guid restructuringRequestId,
        decimal replacementPrincipalAmount,
        int replacementTermMonths,
        DateOnly effectiveDate,
        Guid approvedByUserId,
        DateTimeOffset approvedAt,
        string? approvalNotes)
    {
        EnsureRepaymentScheduleExists();
        if (LoanAccount is null ||
            Sanction is null ||
            LoanProductPolicyVersion is null)
        {
            throw new InvalidOperationException("A loan account, sanction, and effective policy are required.");
        }
        var request = RestructuringRequests.SingleOrDefault(x => x.Id == restructuringRequestId);
        if (request is null)
        {
            throw new InvalidOperationException("Select a restructuring request from this application's history.");
        }
        if (request.Assessment is null)
        {
            throw new InvalidOperationException("The restructuring request must be assessed before approval.");
        }
        if (request.Status != LoanApplicationRestructuringStatus.Pending)
        {
            throw new InvalidOperationException("This restructuring request is already resolved.");
        }
        if (approvedByUserId == Guid.Empty)
        {
            throw new InvalidOperationException("An approval user is required.");
        }
        if (approvedByUserId == request.RequestedByUserId ||
            approvedByUserId == request.Assessment.AssessedByUserId)
        {
            throw new InvalidOperationException("The restructuring approver must be separate from the requester and assessor.");
        }
        EnsureDifferentFromPriorLoanActors(approvedByUserId, "approve a restructuring request");
        if (replacementPrincipalAmount <= 0 ||
            decimal.Round(replacementPrincipalAmount, 4) != replacementPrincipalAmount ||
            replacementPrincipalAmount > DisbursementRecord?.Amount)
        {
            throw new InvalidOperationException("Replacement principal must be positive, have at most four decimals, and not exceed the disbursed amount.");
        }
        if (effectiveDate == default)
        {
            throw new InvalidOperationException("A restructuring effective date is required.");
        }
        var normalizedNotes = NormalizeRequiredLoanNotes(
            approvalNotes,
            "Restructuring approval notes");
        LoanProductPolicyVersion.ValidateSanctionTerm(replacementTermMonths);

        var calculation = LoanAmortizationCalculator.Calculate(
            replacementPrincipalAmount,
            replacementTermMonths,
            LoanProductPolicyVersion,
            effectiveDate);
        RepaymentSchedule!.ReplaceInstallments(
            calculation,
            replacementTermMonths,
            approvedByUserId,
            approvedAt,
            normalizedNotes);
        RepaymentSchedule.LateFeePercent = LoanProductPolicyVersion.LateFeePercent;
        RepaymentSchedule.GracePeriodDays = LoanProductPolicyVersion.GracePeriodDays!.Value;
        RepaymentSchedule.InterestCalculationMethod = LoanProductPolicyVersion.InterestCalculationMethod;
        RepaymentSchedule.RepaymentFrequency = LoanProductPolicyVersion.RepaymentFrequency;

        LoanAccount.ApplyRestructuredPrincipal(replacementPrincipalAmount);
        Sanction.SanctionedAmount = replacementPrincipalAmount;
        Sanction.TermMonths = replacementTermMonths;
        request.Status = LoanApplicationRestructuringStatus.Approved;
        request.ReplacementPrincipalAmount = replacementPrincipalAmount;
        request.ReplacementTermMonths = replacementTermMonths;
        request.EffectiveDate = effectiveDate;
        request.ApprovedByUserId = approvedByUserId;
        request.ApprovedAt = approvedAt;
        request.ApprovalNotes = normalizedNotes;
        Revision++;
    }

    private void EnsureRepaymentScheduleExists()
    {
        if (RepaymentSchedule is null ||
            Status is not (LoanApplicationStatus.RepaymentScheduleRecorded or LoanApplicationStatus.RepaymentRecorded))
        {
            throw new InvalidOperationException("Restructuring requests require a recorded repayment schedule.");
        }
    }

    private void EnsureDifferentFromPriorLoanActors(Guid userId, string action)
    {
        if (userId == Guid.Empty)
        {
            throw new InvalidOperationException("A staff user is required.");
        }
        if (userId == CreatedById ||
            userId == SubmittedByUserId ||
            EligibilityAssessments.Any(x => x.ReviewerUserId == userId) ||
            Approvals.Any(x => x.ApproverUserId == userId) ||
            Sanction?.SanctionedByUserId == userId ||
            DisbursementRecord?.RecordedByUserId == userId ||
            DisbursementRecord?.ApprovedByUserId == userId ||
            DisbursementRequests.Any(x =>
                x.RequestedByUserId == userId || x.ResolvedByUserId == userId) ||
            RepaymentSchedule?.RecordedByUserId == userId ||
            RepaymentSchedule?.Installments
                .SelectMany(x => x.RepaymentEntries)
                .Any(x => x.RecordedByUserId == userId || x.ReceiptConfirmation?.ConfirmedByUserId == userId) == true)
        {
            throw new InvalidOperationException(
                $"Prior application workflow staff cannot {action}.");
        }
    }

    private static string NormalizeRequiredLoanNotes(string? notes, string label)
    {
        var normalizedNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        if (normalizedNotes is null || normalizedNotes.Length > 1000)
        {
            throw new InvalidOperationException($"{label} are required and cannot exceed 1000 characters.");
        }

        return normalizedNotes;
    }

    private void EnsureEligibleForSecurityCapture()
    {
        if (Status != LoanApplicationStatus.Eligible)
        {
            throw new InvalidOperationException("Guarantors and collateral can only be recorded for an eligible application before its approval decision.");
        }
    }

    private static string? NormalizeSecurityNotes(string? notes)
    {
        var normalizedNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        if (normalizedNotes is { Length: > 1000 })
        {
            throw new InvalidOperationException("Notes cannot exceed 1000 characters.");
        }
        return normalizedNotes;
    }

    private void EnsureDraft()
    {
        if (Status != LoanApplicationStatus.Draft)
        {
            throw new InvalidOperationException("Only a draft loan application can be changed.");
        }
    }
}

public enum LoanApplicationStatus
{
    Draft,
    Submitted,
    Eligible,
    Ineligible,
    MoreInformationRequired,
    Approved,
    Declined,
    Sanctioned,
    DisbursementRecorded,
    RepaymentScheduleRecorded,
    RepaymentRecorded
}

public enum LoanEligibilityDecision
{
    Eligible,
    NotEligible,
    MoreInformationRequired
}

public enum LoanApprovalDecision
{
    Approved,
    Declined
}
