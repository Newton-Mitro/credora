using Credora.Domain.Common;

namespace Credora.Domain.Memberships;

public sealed class MemberPortalAccount : OrganizationScopedEntity
{
    public Guid UserId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid MemberId { get; set; }
    public bool IsActive { get; set; } = true;
}
