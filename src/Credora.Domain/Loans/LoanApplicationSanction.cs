using Credora.Domain.Common;

namespace Credora.Domain.Loans;

public sealed class LoanApplicationSanction : OrganizationScopedEntity
{
    public Guid LoanApplicationId { get; set; }
    public decimal SanctionedAmount { get; set; }
    public int? TermMonths { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public Guid SanctionedByUserId { get; set; }
    public DateTimeOffset SanctionedAt { get; set; }
    public string Notes { get; set; } = string.Empty;
}
