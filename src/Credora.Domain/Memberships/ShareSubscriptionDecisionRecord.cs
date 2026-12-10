using Credora.Domain.Common;

namespace Credora.Domain.Memberships;

public sealed class ShareSubscriptionDecisionRecord : OrganizationScopedEntity
{
    public Guid ShareSubscriptionId { get; set; }
    public ShareSubscriptionDecision Decision { get; set; }
    public Guid DecidedByUserId { get; set; }
    public DateTimeOffset DecidedAt { get; set; }
    public string Notes { get; set; } = string.Empty;
}
