using Credora.Domain.Common;

namespace Credora.Infrastructure.Identity;

public sealed class OrganizationRole : OrganizationScopedEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public ICollection<OrganizationRolePermission> Permissions { get; set; } = [];
}
