using Credora.Domain.Common;

namespace Credora.Domain.Loans;

public sealed class LoanAccountSubledgerEntry : OrganizationScopedEntity
{
    public Guid LoanAccountId { get; set; }
    public Guid? LoanApplicationDisbursementRequestId { get; set; }
    public Guid? RepaymentInstallmentId { get; set; }
    public Guid? RepaymentEntryId { get; set; }
    public Guid IdempotencyKey { get; set; }
    public LoanAccountSubledgerEntryType Type { get; set; }
    public decimal Amount { get; set; }
    public decimal PrincipalDelta { get; set; }
    public decimal InterestDelta { get; set; }
    public decimal ChargesDelta { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public DateOnly TransactionDate { get; set; }
    public Guid JournalPostingId { get; set; }
    public Guid PostedByUserId { get; set; }
    public DateTimeOffset PostedAt { get; set; }
    public string Notes { get; set; } = string.Empty;
}

public enum LoanAccountSubledgerEntryType
{
    Disbursement,
    PrincipalRepayment,
    InterestAccrual,
    ChargeAssessment,
    Recovery,
    Closure,
    WriteOff,
    ChargeReversal,
    Reversal
}
