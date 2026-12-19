using Credora.Domain.Common;

namespace Credora.Domain.Loans;

public sealed class LoanApplicationRepaymentSchedule : OrganizationScopedEntity
{
    public Guid LoanApplicationId { get; set; }
    public decimal TotalPrincipal { get; set; }
    public decimal TotalInterest { get; set; }
    public decimal? LateFeePercent { get; set; }
    public int? TermMonths { get; set; }
    public int GracePeriodDays { get; set; }
    public LoanInterestCalculationMethod? InterestCalculationMethod { get; set; }
    public LoanRepaymentFrequency? RepaymentFrequency { get; set; }
    public bool PolicyGenerated { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public Guid RecordedByUserId { get; set; }
    public DateTimeOffset RecordedAt { get; set; }
    public string Notes { get; set; } = string.Empty;
    public ICollection<LoanApplicationRepaymentInstallment> Installments { get; } =
        new List<LoanApplicationRepaymentInstallment>();

    public void ReplaceInstallments(
        LoanAmortizationResult calculation,
        int termMonths,
        Guid recordedByUserId,
        DateTimeOffset recordedAt,
        string notes)
    {
        Installments.Clear();
        TotalPrincipal = calculation.TotalPrincipal;
        TotalInterest = calculation.TotalInterest;
        TermMonths = termMonths;
        RecordedByUserId = recordedByUserId;
        RecordedAt = recordedAt;
        Notes = notes;
        PolicyGenerated = true;
        foreach (var installment in calculation.Installments)
        {
            Installments.Add(new LoanApplicationRepaymentInstallment
            {
                OrganizationId = OrganizationId,
                InstallmentNumber = installment.InstallmentNumber,
                DueDate = installment.DueDate,
                PrincipalAmount = installment.PrincipalAmount,
                InterestAmount = installment.InterestAmount
            });
        }
    }
}

public sealed class LoanApplicationRepaymentInstallment : OrganizationScopedEntity
{
    public Guid RepaymentScheduleId { get; set; }
    public int InstallmentNumber { get; set; }
    public DateOnly DueDate { get; set; }
    public decimal PrincipalAmount { get; set; }
    public decimal InterestAmount { get; set; }
    public decimal LateFeeAmount { get; set; }
    public decimal ScheduledAmount => PrincipalAmount + InterestAmount;
    public ICollection<LoanApplicationRepaymentEntry> RepaymentEntries { get; } =
        new List<LoanApplicationRepaymentEntry>();
}

public sealed class LoanApplicationRepaymentEntry : OrganizationScopedEntity
{
    public Guid LoanApplicationId { get; set; }
    public Guid InstallmentId { get; set; }
    public Guid IdempotencyKey { get; set; }
    public decimal Amount { get; set; }
    public DateOnly PaymentDate { get; set; }
    public Guid RecordedByUserId { get; set; }
    public DateTimeOffset RecordedAt { get; set; }
    public LoanRepaymentChannel Channel { get; set; }
    public Guid? FundingAccountId { get; set; }
    public Guid? TellerSessionId { get; set; }
    public string? BankTransferReference { get; set; }
    public string Notes { get; set; } = string.Empty;
    public LoanApplicationRepaymentReceiptConfirmation? ReceiptConfirmation { get; set; }
    public bool IsReversed { get; set; }
    public Guid? ReversalJournalPostingId { get; set; }
    public Guid? ReversedByUserId { get; set; }
    public DateTimeOffset? ReversedAt { get; set; }
}

public sealed class LoanApplicationRepaymentReversal : OrganizationScopedEntity
{
    public Guid LoanApplicationId { get; set; }
    public Guid RepaymentEntryId { get; set; }
    public Guid IdempotencyKey { get; set; }
    public decimal Amount { get; set; }
    public DateOnly ReversalDate { get; set; }
    public string Reason { get; set; } = string.Empty;
    public LoanApplicationRepaymentReversalStatus Status { get; set; } =
        LoanApplicationRepaymentReversalStatus.Pending;
    public Guid RequestedByUserId { get; set; }
    public DateTimeOffset RequestedAt { get; set; }
    public Guid? ApprovedByUserId { get; set; }
    public DateTimeOffset? ApprovedAt { get; set; }
    public string? ApprovalNotes { get; set; }
    public Guid? JournalPostingId { get; set; }
}

public enum LoanApplicationRepaymentReversalStatus
{
    Pending,
    Approved,
    Rejected
}

public sealed class LoanApplicationRepaymentReceiptConfirmation : OrganizationScopedEntity
{
    public Guid RepaymentEntryId { get; set; }
    public Guid ConfirmedByUserId { get; set; }
    public DateTimeOffset ConfirmedAt { get; set; }
    public string EvidenceNotes { get; set; } = string.Empty;
}

public sealed record LoanApplicationRepaymentInstallmentInput(DateOnly DueDate, decimal PrincipalAmount);
