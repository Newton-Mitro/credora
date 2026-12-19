using Credora.Domain.Common;

namespace Credora.Domain.Loans;

public sealed class LoanAccount : OrganizationScopedEntity
{
    public Guid LoanApplicationId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid LoanProductId { get; set; }
    public Guid? LoanProductPolicyVersionId { get; set; }
    public Guid? LoanReceivableAccountId { get; set; }
    public Guid? InterestIncomeAccountId { get; set; }
    public Guid? ProcessingFeeIncomeAccountId { get; set; }
    public Guid? LateFeeIncomeAccountId { get; set; }
    public Guid? WriteOffExpenseAccountId { get; set; }
    public Guid? BranchId { get; set; }
    public string AccountReference { get; set; } = string.Empty;
    public string CurrencyCode { get; set; } = string.Empty;
    public decimal DisbursedPrincipal { get; private set; }
    public decimal PrincipalOutstanding { get; private set; }
    public decimal AccruedInterest { get; private set; }
    public decimal OutstandingCharges { get; private set; }
    public LoanAccountStatus Status { get; private set; } = LoanAccountStatus.Active;
    public int Revision { get; private set; }
    public DateTimeOffset OpenedAt { get; set; }
    public Guid OpenedByUserId { get; set; }
    public LoanApplication LoanApplication { get; set; } = null!;
    public ICollection<LoanAccountSubledgerEntry> SubledgerEntries { get; } =
        new List<LoanAccountSubledgerEntry>();
    public ICollection<LoanAccountLifecycleAction> LifecycleActions { get; } =
        new List<LoanAccountLifecycleAction>();

    public decimal TotalOutstanding => PrincipalOutstanding + AccruedInterest + OutstandingCharges;

    public void ApplyRestructuredPrincipal(decimal replacementPrincipalAmount)
    {
        if (Status != LoanAccountStatus.Active ||
            replacementPrincipalAmount <= 0 ||
            decimal.Round(replacementPrincipalAmount, 4) != replacementPrincipalAmount)
        {
            throw new InvalidOperationException("A positive replacement principal is required.");
        }
        PrincipalOutstanding = replacementPrincipalAmount;
        Revision++;
    }

    public static LoanAccount OpenFromPostedDisbursement(
        LoanApplication application,
        LoanProduct product,
        decimal processingFeeAmount,
        Guid? branchId,
        Guid openedByUserId,
        DateTimeOffset openedAt)
    {
        var disbursement = application.DisbursementRecord;
        if (application.Status != LoanApplicationStatus.DisbursementRecorded ||
            disbursement is null ||
            !disbursement.DisbursementRequestId.HasValue ||
            !disbursement.JournalPostingId.HasValue ||
            !disbursement.TransactionDate.HasValue ||
            disbursement.ApprovedByUserId != openedByUserId ||
            openedByUserId == Guid.Empty ||
            disbursement.Amount <= 0 ||
            decimal.Round(disbursement.Amount, 4) != disbursement.Amount)
        {
            throw new InvalidOperationException(
                "A loan account can only be opened by the checker for a posted disbursement.");
        }
        if (product.Id != application.LoanProductId ||
            product.OrganizationId != application.OrganizationId ||
            processingFeeAmount < 0 ||
            decimal.Round(processingFeeAmount, 4) != processingFeeAmount)
        {
            throw new InvalidOperationException("The product and processing fee do not match the posted loan.");
        }
        if (application.LoanAccount is not null)
        {
            throw new InvalidOperationException("This loan application already has a servicing account.");
        }

        var request = application.DisbursementRequests.SingleOrDefault(x =>
            x.Id == disbursement.DisbursementRequestId.Value);
        if (request is null ||
            request.Status != LoanDisbursementRequestStatus.Posted ||
            request.JournalPostingId != disbursement.JournalPostingId ||
            request.RequestedByUserId != disbursement.RecordedByUserId)
        {
            throw new InvalidOperationException(
                "The posted payout request must be loaded before opening its loan account.");
        }

        var accountId = Guid.NewGuid();
        var account = new LoanAccount
        {
            Id = accountId,
            OrganizationId = application.OrganizationId,
            LoanApplicationId = application.Id,
            CustomerId = application.CustomerId,
            LoanProductId = application.LoanProductId,
            LoanProductPolicyVersionId = application.LoanProductPolicyVersionId,
            LoanReceivableAccountId = disbursement.LoanReceivableAccountId,
            InterestIncomeAccountId = product.InterestIncomeAccountId,
            ProcessingFeeIncomeAccountId = product.ProcessingFeeIncomeAccountId,
            LateFeeIncomeAccountId = product.LateFeeIncomeAccountId,
            WriteOffExpenseAccountId = product.WriteOffExpenseAccountId,
            BranchId = branchId,
            AccountReference = $"LA-{accountId:N}".ToUpperInvariant(),
            CurrencyCode = disbursement.CurrencyCode,
            DisbursedPrincipal = disbursement.Amount,
            PrincipalOutstanding = disbursement.Amount,
            OutstandingCharges = processingFeeAmount,
            OpenedAt = openedAt,
            OpenedByUserId = openedByUserId
        };
        account.SubledgerEntries.Add(new LoanAccountSubledgerEntry
        {
            OrganizationId = application.OrganizationId,
            LoanAccountId = account.Id,
            LoanApplicationDisbursementRequestId = request.Id,
            IdempotencyKey = request.IdempotencyKey,
            Type = LoanAccountSubledgerEntryType.Disbursement,
            Amount = disbursement.Amount + processingFeeAmount,
            PrincipalDelta = disbursement.Amount,
            ChargesDelta = processingFeeAmount,
            CurrencyCode = disbursement.CurrencyCode,
            TransactionDate = disbursement.TransactionDate.Value,
            JournalPostingId = disbursement.JournalPostingId.Value,
            PostedByUserId = openedByUserId,
            PostedAt = openedAt,
            Notes = disbursement.Notes
        });
        return account;
    }

    public LoanAccountSubledgerEntry AccrueScheduledInterest(
        LoanApplicationRepaymentInstallment installment,
        Guid idempotencyKey,
        Guid journalPostingId,
        Guid postedByUserId,
        DateTimeOffset postedAt)
    {
        if (Status != LoanAccountStatus.Active ||
            installment.InterestAmount <= 0 ||
            idempotencyKey == Guid.Empty ||
            journalPostingId == Guid.Empty ||
            postedByUserId == Guid.Empty)
        {
            throw new InvalidOperationException("A positive due installment interest amount is required.");
        }
        if (SubledgerEntries.Any(x => x.RepaymentInstallmentId == installment.Id))
        {
            throw new InvalidOperationException("Interest for this installment has already been accrued.");
        }

        var entry = new LoanAccountSubledgerEntry
        {
            OrganizationId = OrganizationId,
            LoanAccountId = Id,
            RepaymentInstallmentId = installment.Id,
            IdempotencyKey = idempotencyKey,
            Type = LoanAccountSubledgerEntryType.InterestAccrual,
            Amount = installment.InterestAmount,
            InterestDelta = installment.InterestAmount,
            CurrencyCode = CurrencyCode,
            TransactionDate = installment.DueDate,
            JournalPostingId = journalPostingId,
            PostedByUserId = postedByUserId,
            PostedAt = postedAt,
            Notes = $"Scheduled interest accrued for installment {installment.InstallmentNumber}."
        };
        AccruedInterest += installment.InterestAmount;
        Revision++;
        SubledgerEntries.Add(entry);
        return entry;
    }

    public LoanAccountSubledgerEntry ApplyConfirmedRepayment(
        LoanApplicationRepaymentEntry repaymentEntry,
        LoanApplicationRepaymentInstallment installment,
        Guid journalPostingId,
        Guid postedByUserId,
        DateTimeOffset postedAt)
    {
        if (Status != LoanAccountStatus.Active ||
            repaymentEntry.Amount <= 0 ||
            installment.Id != repaymentEntry.InstallmentId ||
            journalPostingId == Guid.Empty ||
            postedByUserId == Guid.Empty)
        {
            throw new InvalidOperationException("A positive confirmed repayment is required.");
        }
        if (SubledgerEntries.Any(x => x.RepaymentEntryId == repaymentEntry.Id))
        {
            throw new InvalidOperationException("This repayment has already been posted to the loan account.");
        }

        var previouslyConfirmedAmount = installment.RepaymentEntries
            .Where(x => x.Id != repaymentEntry.Id &&
                        x.ReceiptConfirmation is not null)
            .Sum(x => x.Amount);
        var interestRemaining = decimal.Max(
            0m,
            installment.InterestAmount -
            decimal.Min(previouslyConfirmedAmount, installment.InterestAmount));
        var interestPaid = decimal.Min(repaymentEntry.Amount, interestRemaining);
        var principalPaid = repaymentEntry.Amount - interestPaid;
        if (principalPaid > PrincipalOutstanding)
        {
            throw new InvalidOperationException("Repayment exceeds the loan account's principal outstanding.");
        }

        PrincipalOutstanding = decimal.Round(PrincipalOutstanding - principalPaid, 4);
        AccruedInterest = decimal.Round(
            decimal.Max(0m, AccruedInterest - interestPaid),
            4);
        Revision++;
        var entry = new LoanAccountSubledgerEntry
        {
            OrganizationId = OrganizationId,
            LoanAccountId = Id,
            RepaymentInstallmentId = installment.Id,
            RepaymentEntryId = repaymentEntry.Id,
            IdempotencyKey = repaymentEntry.IdempotencyKey,
            Type = LoanAccountSubledgerEntryType.PrincipalRepayment,
            Amount = repaymentEntry.Amount,
            PrincipalDelta = -principalPaid,
            InterestDelta = -interestPaid,
            ChargesDelta = 0m,
            CurrencyCode = CurrencyCode,
            TransactionDate = repaymentEntry.PaymentDate,
            JournalPostingId = journalPostingId,
            PostedByUserId = postedByUserId,
            PostedAt = postedAt,
            Notes = $"Confirmed repayment for installment {installment.InstallmentNumber}."
        };
        SubledgerEntries.Add(entry);
        return entry;
    }

    public LoanAccountSubledgerEntry AssessLateFee(
        LoanApplicationRepaymentInstallment installment,
        decimal lateFeePercent,
        Guid idempotencyKey,
        Guid journalPostingId,
        Guid postedByUserId,
        DateTimeOffset postedAt)
    {
        if (Status != LoanAccountStatus.Active ||
            installment.LateFeeAmount > 0 ||
            lateFeePercent < 0 ||
            lateFeePercent > 100 ||
            idempotencyKey == Guid.Empty ||
            journalPostingId == Guid.Empty ||
            postedByUserId == Guid.Empty)
        {
            throw new InvalidOperationException("An unassessed positive late-fee policy is required.");
        }
        if (SubledgerEntries.Any(x =>
                x.RepaymentInstallmentId == installment.Id &&
                x.Type == LoanAccountSubledgerEntryType.ChargeAssessment))
        {
            throw new InvalidOperationException("A late fee has already been assessed for this installment.");
        }

        var confirmedAmount = installment.RepaymentEntries
            .Where(x => x.ReceiptConfirmation is not null)
            .Sum(x => x.Amount);
        var remainingScheduled = decimal.Max(
            0m,
            installment.ScheduledAmount - confirmedAmount);
        var fee = decimal.Round(
            remainingScheduled * lateFeePercent / 100m,
            4,
            MidpointRounding.AwayFromZero);
        if (fee <= 0)
        {
            throw new InvalidOperationException("The overdue installment does not produce a positive late fee.");
        }

        installment.LateFeeAmount = fee;
        OutstandingCharges = decimal.Round(OutstandingCharges + fee, 4);
        Revision++;
        var entry = new LoanAccountSubledgerEntry
        {
            OrganizationId = OrganizationId,
            LoanAccountId = Id,
            RepaymentInstallmentId = installment.Id,
            IdempotencyKey = idempotencyKey,
            Type = LoanAccountSubledgerEntryType.ChargeAssessment,
            Amount = fee,
            ChargesDelta = fee,
            CurrencyCode = CurrencyCode,
            TransactionDate = installment.DueDate,
            JournalPostingId = journalPostingId,
            PostedByUserId = postedByUserId,
            PostedAt = postedAt,
            Notes = $"Late fee assessed for overdue installment {installment.InstallmentNumber}."
        };
        SubledgerEntries.Add(entry);
        return entry;
    }

    public LoanAccountSubledgerEntry ReverseConfirmedRepayment(
        LoanApplicationRepaymentEntry repaymentEntry,
        LoanApplicationRepaymentReversal reversal,
        Guid journalPostingId,
        Guid postedByUserId,
        DateTimeOffset postedAt)
    {
        if (Status != LoanAccountStatus.Active ||
            repaymentEntry.Amount <= 0 ||
            repaymentEntry.ReceiptConfirmation is null ||
            repaymentEntry.IsReversed ||
            reversal.Status != LoanApplicationRepaymentReversalStatus.Approved ||
            journalPostingId == Guid.Empty ||
            postedByUserId == Guid.Empty)
        {
            throw new InvalidOperationException("A pending confirmed repayment and approved reversal are required.");
        }
        if (SubledgerEntries.Any(x =>
                x.RepaymentEntryId == repaymentEntry.Id &&
                x.Type == LoanAccountSubledgerEntryType.Reversal))
        {
            throw new InvalidOperationException("This repayment has already been reversed.");
        }
        var originalEntry = SubledgerEntries.SingleOrDefault(x =>
            x.RepaymentEntryId == repaymentEntry.Id &&
            x.Type == LoanAccountSubledgerEntryType.PrincipalRepayment);
        if (originalEntry is null)
        {
            throw new InvalidOperationException("The original repayment subledger posting was not found.");
        }

        var principalRestored = -originalEntry.PrincipalDelta;
        var interestRestored = -originalEntry.InterestDelta;
        PrincipalOutstanding = decimal.Round(PrincipalOutstanding + principalRestored, 4);
        AccruedInterest = decimal.Round(AccruedInterest + interestRestored, 4);
        repaymentEntry.IsReversed = true;
        repaymentEntry.ReversalJournalPostingId = journalPostingId;
        repaymentEntry.ReversedByUserId = postedByUserId;
        repaymentEntry.ReversedAt = postedAt;
        Revision++;

        var entry = new LoanAccountSubledgerEntry
        {
            OrganizationId = OrganizationId,
            LoanAccountId = Id,
            RepaymentEntryId = repaymentEntry.Id,
            RepaymentInstallmentId = repaymentEntry.InstallmentId,
            IdempotencyKey = reversal.IdempotencyKey,
            Type = LoanAccountSubledgerEntryType.Reversal,
            Amount = repaymentEntry.Amount,
            PrincipalDelta = principalRestored,
            InterestDelta = interestRestored,
            ChargesDelta = 0m,
            CurrencyCode = CurrencyCode,
            TransactionDate = reversal.ReversalDate,
            JournalPostingId = journalPostingId,
            PostedByUserId = postedByUserId,
            PostedAt = postedAt,
            Notes = $"Confirmed repayment reversed: {reversal.Reason}"
        };
        SubledgerEntries.Add(entry);
        return entry;
    }

    public LoanAccountSubledgerEntry ReverseLateFee(
        LoanApplicationRepaymentInstallment installment,
        Guid idempotencyKey,
        Guid journalPostingId,
        Guid postedByUserId,
        DateTimeOffset postedAt,
        string reason)
    {
        if (Status != LoanAccountStatus.Active ||
            installment.LateFeeAmount <= 0 ||
            idempotencyKey == Guid.Empty ||
            journalPostingId == Guid.Empty ||
            postedByUserId == Guid.Empty)
        {
            throw new InvalidOperationException("A positive assessed late fee is required.");
        }
        var originalEntry = SubledgerEntries.SingleOrDefault(x =>
            x.RepaymentInstallmentId == installment.Id &&
            x.Type == LoanAccountSubledgerEntryType.ChargeAssessment);
        if (originalEntry is null)
        {
            throw new InvalidOperationException("The original late-fee subledger posting was not found.");
        }
        if (SubledgerEntries.Any(x =>
                x.RepaymentInstallmentId == installment.Id &&
                x.Type == LoanAccountSubledgerEntryType.ChargeReversal))
        {
            throw new InvalidOperationException("This late fee has already been reversed.");
        }

        var reversedAmount = originalEntry.ChargesDelta;
        OutstandingCharges = decimal.Round(
            decimal.Max(0m, OutstandingCharges - reversedAmount),
            4);
        installment.LateFeeAmount = 0m;
        Revision++;

        var entry = new LoanAccountSubledgerEntry
        {
            OrganizationId = OrganizationId,
            LoanAccountId = Id,
            RepaymentInstallmentId = installment.Id,
            IdempotencyKey = idempotencyKey,
            Type = LoanAccountSubledgerEntryType.ChargeReversal,
            Amount = reversedAmount,
            ChargesDelta = -reversedAmount,
            CurrencyCode = CurrencyCode,
            TransactionDate = installment.DueDate,
            JournalPostingId = journalPostingId,
            PostedByUserId = postedByUserId,
            PostedAt = postedAt,
            Notes = $"Late fee reversed: {reason}"
        };
        SubledgerEntries.Add(entry);
        return entry;
    }

    public LoanAccountSubledgerEntry ApplyLifecycleAction(
        LoanAccountLifecycleAction action,
        Guid journalPostingId,
        Guid postedByUserId,
        DateTimeOffset postedAt)
    {
        if (Status != LoanAccountStatus.Active ||
            action.Status == LoanAccountLifecycleActionStatus.Approved ||
            action.Amount <= 0 ||
            decimal.Round(action.Amount, 4) != action.Amount ||
            journalPostingId == Guid.Empty ||
            postedByUserId == Guid.Empty)
        {
            throw new InvalidOperationException("A positive pending lifecycle action is required.");
        }

        decimal principalDelta;
        decimal interestDelta;
        decimal chargesDelta;
        LoanAccountSubledgerEntryType type;
        if (action.Type == LoanAccountLifecycleActionType.Payoff)
        {
            if (action.Amount != TotalOutstanding)
            {
                throw new InvalidOperationException("Payoff amount must equal the complete outstanding balance.");
            }
            principalDelta = -PrincipalOutstanding;
            interestDelta = -AccruedInterest;
            chargesDelta = -OutstandingCharges;
            type = LoanAccountSubledgerEntryType.Closure;
        }
        else if (action.Type == LoanAccountLifecycleActionType.Settlement)
        {
            if (action.Amount >= TotalOutstanding ||
                action.WaivedAmount != TotalOutstanding - action.Amount)
            {
                throw new InvalidOperationException("Settlement amount and waiver must equal the outstanding balance.");
            }
            principalDelta = -PrincipalOutstanding;
            interestDelta = -AccruedInterest;
            chargesDelta = -OutstandingCharges;
            type = LoanAccountSubledgerEntryType.Closure;
        }
        else if (action.Type == LoanAccountLifecycleActionType.WriteOff)
        {
            if (action.Amount != TotalOutstanding)
            {
                throw new InvalidOperationException("Write-off amount must equal the complete outstanding balance.");
            }
            principalDelta = -PrincipalOutstanding;
            interestDelta = -AccruedInterest;
            chargesDelta = -OutstandingCharges;
            type = LoanAccountSubledgerEntryType.WriteOff;
        }
        else
        {
            if (action.Amount > TotalOutstanding)
            {
                throw new InvalidOperationException("Recovery amount cannot exceed the complete outstanding balance.");
            }
            var chargePaid = decimal.Min(action.Amount, OutstandingCharges);
            var remaining = action.Amount - chargePaid;
            var interestPaid = decimal.Min(remaining, AccruedInterest);
            remaining -= interestPaid;
            var principalPaid = decimal.Min(remaining, PrincipalOutstanding);
            principalDelta = -principalPaid;
            interestDelta = -interestPaid;
            chargesDelta = -chargePaid;
            type = LoanAccountSubledgerEntryType.Recovery;
        }

        PrincipalOutstanding = decimal.Round(PrincipalOutstanding + principalDelta, 4);
        AccruedInterest = decimal.Round(AccruedInterest + interestDelta, 4);
        OutstandingCharges = decimal.Round(OutstandingCharges + chargesDelta, 4);
        if (action.Type != LoanAccountLifecycleActionType.Recovery &&
            (PrincipalOutstanding != 0 ||
             AccruedInterest != 0 ||
             OutstandingCharges != 0))
        {
            throw new InvalidOperationException("The lifecycle action did not fully clear the loan balance.");
        }
        if (action.Type != LoanAccountLifecycleActionType.Recovery)
        {
            Status = LoanAccountStatus.Closed;
        }
        action.Status = LoanAccountLifecycleActionStatus.Approved;
        action.JournalPostingId = journalPostingId;
        Revision++;

        var entry = new LoanAccountSubledgerEntry
        {
            OrganizationId = OrganizationId,
            LoanAccountId = Id,
            IdempotencyKey = action.IdempotencyKey,
            Type = type,
            Amount = action.Amount,
            PrincipalDelta = principalDelta,
            InterestDelta = interestDelta,
            ChargesDelta = chargesDelta,
            CurrencyCode = CurrencyCode,
            TransactionDate = action.EffectiveDate,
            JournalPostingId = journalPostingId,
            PostedByUserId = postedByUserId,
            PostedAt = postedAt,
            Notes = $"{action.Type} approved: {action.Notes}"
        };
        SubledgerEntries.Add(entry);
        return entry;
    }
}

public enum LoanAccountStatus
{
    Active,
    Closed
}
