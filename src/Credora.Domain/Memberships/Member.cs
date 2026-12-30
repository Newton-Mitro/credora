using Credora.Domain.Common;
using Credora.Domain.Customers;

namespace Credora.Domain.Memberships;

public sealed class Member : OrganizationScopedEntity
{
    public Guid CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public string MemberNumber { get; set; } = string.Empty;
    public MemberStatus Status { get; set; } = MemberStatus.PendingApproval;
    public DateTimeOffset? ActivatedAt { get; set; }
}

public enum MemberStatus
{
    PendingApproval,
    Active,
    Suspended,
    Resigned,
    Cancelled
}
