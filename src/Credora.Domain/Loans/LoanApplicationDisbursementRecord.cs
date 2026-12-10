using Credora.Domain.Common;

namespace Credora.Domain.Loans;

public sealed class LoanApplicationDisbursementRecord : OrganizationScopedEntity
{
    public Guid LoanApplicationId { get; set; }
    public decimal Amount { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public Guid RecordedByUserId { get; set; }
    public DateTimeOffset RecordedAt { get; set; }
    public string Notes { get; set; } = string.Empty;
}
