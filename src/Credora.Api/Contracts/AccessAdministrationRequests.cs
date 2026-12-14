using System.ComponentModel.DataAnnotations;

namespace Credora.Api.Contracts;

public sealed record CreateOrganizationRoleRequest(
    [param: Required, StringLength(50, MinimumLength = 2)] string Code,
    [param: Required, StringLength(100, MinimumLength = 2)] string Name,
    [param: MinLength(1)] IReadOnlyList<string> Permissions);

public sealed record UpdateOrganizationRoleRequest(
    [param: Required, StringLength(100, MinimumLength = 2)] string Name,
    [param: MinLength(1)] IReadOnlyList<string> Permissions);

public sealed record UpdateOrganizationUserAssignmentRequest(
    Guid RoleId,
    bool IsActive,
    Guid? BranchId = null);

public sealed record AddExistingOrganizationStaffRequest(
    [param: Required, EmailAddress, StringLength(256)] string Email,
    Guid RoleId,
    Guid? BranchId = null);

public sealed record OrganizationStaffBranchOption(Guid Id, string Code, string Name);

public sealed record UpdateOrganizationOwnerPermissionsRequest(
    [param: MinLength(1)] IReadOnlyList<string> Permissions);

public sealed record OrganizationStaffAssignmentResponse(
    Guid UserId,
    string DisplayName,
    string? Email,
    Guid RoleId,
    string RoleCode,
    string RoleName,
    Guid? BranchId,
    bool IsActive,
    bool UserIsActive,
    bool EmailConfirmed);
