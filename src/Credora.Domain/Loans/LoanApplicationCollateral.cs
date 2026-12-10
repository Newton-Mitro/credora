using Credora.Domain.Common;

namespace Credora.Domain.Loans;

public sealed class LoanApplicationCollateral : OrganizationScopedEntity
{
    public Guid LoanApplicationId { get; set; }
    public Guid? OwnerCustomerId { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? Notes { get; set; }
}
