using Credora.Domain.Common;

namespace Credora.Domain.Loans;

public sealed class LoanApplicationDisbursementRecord : OrganizationScopedEntity
{
    public Guid LoanApplicationId { get; set; }
    public decimal Amount { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public Guid? DisbursementRequestId { get; set; }
    public LoanDisbursementChannel? Channel { get; set; }
    public Guid? LoanReceivableAccountId { get; set; }
    public Guid? FundingAccountId { get; set; }
    public Guid? TellerSessionId { get; set; }
    public string? BankTransferReference { get; set; }
    public DateOnly? TransactionDate { get; set; }
    public Guid RecordedByUserId { get; set; }
    public DateTimeOffset RecordedAt { get; set; }
    public Guid? ApprovedByUserId { get; set; }
    public DateTimeOffset? ApprovedAt { get; set; }
    public Guid? JournalPostingId { get; set; }
    public string Notes { get; set; } = string.Empty;
}
