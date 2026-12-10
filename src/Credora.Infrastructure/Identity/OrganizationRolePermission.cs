namespace Credora.Infrastructure.Identity;

public sealed class OrganizationRolePermission
{
    public Guid OrganizationId { get; set; }
    public Guid RoleId { get; set; }
    public string PermissionCode { get; set; } = string.Empty;
}
