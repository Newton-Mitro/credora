namespace Credora.Infrastructure.Identity;

public sealed class OrganizationUserAssignmentRole
{
    public Guid UserId { get; set; }
    public Guid OrganizationId { get; set; }
    public Guid RoleId { get; set; }
    public OrganizationUserAssignment Assignment { get; set; } = null!;
    public OrganizationRole Role { get; set; } = null!;
}
