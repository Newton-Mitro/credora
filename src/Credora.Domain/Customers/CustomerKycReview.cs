using Credora.Domain.Common;

namespace Credora.Domain.Customers;

public sealed class CustomerKycReview : OrganizationScopedEntity
{
    public Guid CustomerId { get; set; }
    public Guid ReviewerUserId { get; set; }
    public CustomerKycDecision Decision { get; set; }
    public string EvidenceSummary { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public DateTimeOffset ReviewedAt { get; set; }
}
