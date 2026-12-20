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
    Guid? RoleId,
    bool IsActive,
    Guid? BranchId = null,
    IReadOnlyList<Guid>? RoleIds = null);

public sealed record AddExistingOrganizationStaffRequest(
    [param: Required, EmailAddress, StringLength(256)] string Email,
    Guid? RoleId = null,
    Guid? BranchId = null,
    IReadOnlyList<Guid>? RoleIds = null) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (RoleId is null && (RoleIds is null || RoleIds.Count == 0))
        {
            yield return new ValidationResult("Select at least one organization role.", [nameof(RoleIds)]);
        }
    }
}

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
    bool EmailConfirmed,
    IReadOnlyList<Guid> RoleIds,
    IReadOnlyList<OrganizationStaffRoleSummary> Roles);

public sealed record OrganizationStaffRoleSummary(Guid Id, string Code, string Name);
