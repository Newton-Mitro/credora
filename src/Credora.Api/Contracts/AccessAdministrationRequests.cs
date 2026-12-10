using System.ComponentModel.DataAnnotations;

namespace Credora.Api.Contracts;

public sealed record CreateOrganizationRoleRequest(
    [param: Required, StringLength(50, MinimumLength = 2)] string Code,
    [param: Required, StringLength(100, MinimumLength = 2)] string Name,
    [param: MinLength(1)] IReadOnlyList<string> Permissions);

public sealed record AssignOrganizationUserRequest(Guid UserId, Guid RoleId);
