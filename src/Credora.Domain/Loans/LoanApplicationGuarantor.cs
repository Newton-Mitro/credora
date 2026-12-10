using Credora.Domain.Common;

namespace Credora.Domain.Loans;

public sealed class LoanApplicationGuarantor : OrganizationScopedEntity
{
    public Guid LoanApplicationId { get; set; }
    public Guid GuarantorCustomerId { get; set; }
    public string Relationship { get; set; } = string.Empty;
    public string? Notes { get; set; }
}
