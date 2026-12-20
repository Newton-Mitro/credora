using Credora.Domain.Common;

namespace Credora.Infrastructure.Identity;

public sealed class OrganizationUserAssignment : AuditableEntity
{
    public Guid UserId { get; set; }
    public Guid OrganizationId { get; set; }
    public Guid RoleId { get; set; }
    public Guid? BranchId { get; set; }
    public bool IsActive { get; set; } = true;
    public CredoraUser User { get; set; } = null!;
    public OrganizationRole Role { get; set; } = null!;
    public ICollection<OrganizationUserAssignmentRole> RoleAssignments { get; set; } = [];
}
