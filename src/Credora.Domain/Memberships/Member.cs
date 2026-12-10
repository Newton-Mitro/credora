using Credora.Domain.Common;

namespace Credora.Domain.Memberships;

public sealed class Member : OrganizationScopedEntity
{
    public Guid CustomerId { get; set; }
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
