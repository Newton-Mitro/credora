using Credora.Api.Authorization;
using Credora.Api.Branches;
using Credora.Api.Contracts;
using Credora.Application.Abstractions;
using Credora.Infrastructure.Data;
using Credora.Infrastructure.Identity;
using Credora.Infrastructure.Organization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Credora.Api.Controllers;

[ApiController]
[Authorize(Policy = PermissionCodes.OrganizationStaffManage)]
[Route("api/v1/organization-access/{organizationId:guid}")]
public sealed class AccessAdministrationController(
    CredoraDbContext db,
    RequestOrganizationContext organizationContext) : ControllerBase
{
    [HttpGet("staff-capacity")]
    public async Task<ActionResult<OrganizationStaffSeatCapacityResponse>> GetStaffCapacity(
        Guid organizationId,
        CancellationToken cancellationToken)
    {
        if (organizationContext.OrganizationId != organizationId) return NotFound();
        var capacity = await OrganizationStaffSeatCapacity.GetAsync(
            db, organizationId, DateTimeOffset.UtcNow, cancellationToken);
        return capacity is null ? NotFound() : Ok(capacity);
    }

    [HttpGet("roles")]
    public async Task<ActionResult<IReadOnlyList<OrganizationRole>>> GetRoles(
        Guid organizationId,
        CancellationToken cancellationToken)
    {
        if (organizationContext.OrganizationId != organizationId) return NotFound();
        if (!await db.Organizations.AnyAsync(x => x.Id == organizationId, cancellationToken)) return NotFound();
        organizationContext.SetOrganization(organizationId);

        return await db.OrganizationRoles.AsNoTracking()
            .Include(x => x.Permissions)
            .OrderBy(x => x.Code)
            .ToListAsync(cancellationToken);
    }

    [HttpPost("roles")]
    public async Task<ActionResult<OrganizationRole>> CreateRole(
        Guid organizationId,
        CreateOrganizationRoleRequest request,
        CancellationToken cancellationToken)
    {
        if (organizationContext.OrganizationId != organizationId) return NotFound();
        if (!await db.Organizations.AnyAsync(x => x.Id == organizationId, cancellationToken)) return NotFound();

        var code = request.Code.Trim().ToUpperInvariant();
        if (code == "OWNER") return BadRequest("The organization owner role is managed by the platform.");
        if (await db.OrganizationRoles.IgnoreQueryFilters()
                .AnyAsync(x => x.OrganizationId == organizationId && x.Code == code, cancellationToken))
        {
            return Conflict("A role with this code already exists in the organization.");
        }

        var permissions = NormalizePermissions(request.Permissions);
        if (permissions is null)
        {
            return BadRequest("One or more permissions are invalid or duplicated.");
        }

        organizationContext.SetOrganization(organizationId);
        var role = new OrganizationRole
        {
            OrganizationId = organizationId,
            Code = code,
            Name = request.Name.Trim(),
            Permissions = permissions.Select(permission => new OrganizationRolePermission
            {
                OrganizationId = organizationId,
                PermissionCode = permission
            }).ToList()
        };
        db.OrganizationRoles.Add(role);
        await db.SaveChangesAsync(cancellationToken);
        return Ok(role);
    }

    [HttpPut("roles/{roleId:guid}")]
    public async Task<ActionResult<OrganizationRole>> UpdateRole(
        Guid organizationId,
        Guid roleId,
        UpdateOrganizationRoleRequest request,
        CancellationToken cancellationToken)
    {
        if (organizationContext.OrganizationId != organizationId) return NotFound();
        if (!await db.Organizations.AnyAsync(x => x.Id == organizationId, cancellationToken)) return NotFound();
        var permissions = NormalizePermissions(request.Permissions);
        if (permissions is null)
        {
            return BadRequest("One or more permissions are invalid or duplicated.");
        }
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length is < 2 or > 100)
        {
            return BadRequest("Role name must be between 2 and 100 characters.");
        }

        organizationContext.SetOrganization(organizationId);
        var role = await db.OrganizationRoles
            .Include(x => x.Permissions)
            .SingleOrDefaultAsync(x => x.Id == roleId, cancellationToken);
        if (role is null) return NotFound("Role was not found in the organization.");
        if (role.Code == "OWNER") return Conflict("The organization owner role cannot be edited.");

        var requestedPermissions = permissions.ToHashSet(StringComparer.Ordinal);
        foreach (var existingPermission in role.Permissions
                     .Where(x => !requestedPermissions.Contains(x.PermissionCode))
                     .ToArray())
        {
            role.Permissions.Remove(existingPermission);
            db.OrganizationRolePermissions.Remove(existingPermission);
        }
        var existingCodes = role.Permissions.Select(x => x.PermissionCode).ToHashSet(StringComparer.Ordinal);
        foreach (var permission in requestedPermissions.Where(x => !existingCodes.Contains(x)))
        {
            role.Permissions.Add(new OrganizationRolePermission
            {
                OrganizationId = organizationId,
                PermissionCode = permission
            });
        }
        role.Name = request.Name.Trim();

        await db.SaveChangesAsync(cancellationToken);
        return Ok(role);
    }

    [HttpGet("assignments")]
    public async Task<ActionResult<PagedResponse<OrganizationStaffAssignmentResponse>>> GetAssignments(
        Guid organizationId,
        [FromQuery] PaginationQuery pagination,
        CancellationToken cancellationToken)
    {
        if (organizationContext.OrganizationId != organizationId) return NotFound();
        if (!await db.Organizations.AnyAsync(x => x.Id == organizationId, cancellationToken)) return NotFound();
        if (!pagination.IsValid) return BadRequest(PaginationQuery.InvalidMessage);
        organizationContext.SetOrganization(organizationId);

        var query = db.OrganizationUserAssignments.AsNoTracking()
            .Where(x => x.OrganizationId == organizationId);
        var search = pagination.Search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            var normalizedSearch = search.ToLowerInvariant();
            query = query.Where(x =>
                x.User.DisplayName.ToLower().Contains(normalizedSearch) ||
                (x.User.Email != null && x.User.Email.ToLower().Contains(normalizedSearch)));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var assignments = await query
            .Include(x => x.User)
            .Include(x => x.Role)
            .Include(x => x.RoleAssignments)
            .ThenInclude(x => x.Role)
            .OrderBy(x => x.User.DisplayName)
            .ThenBy(x => x.UserId)
            .Skip((int)pagination.Offset)
            .Take(pagination.PageSize)
            .ToListAsync(cancellationToken);
        var items = assignments.Select(assignment => ToStaffAssignmentResponse(assignment)).ToArray();
        return Ok(new PagedResponse<OrganizationStaffAssignmentResponse>(
            items, pagination.Page, pagination.PageSize, totalCount));
    }

    [HttpGet("branches")]
    public async Task<ActionResult<IReadOnlyList<OrganizationStaffBranchOption>>> GetBranches(
        Guid organizationId,
        CancellationToken cancellationToken)
    {
        if (organizationContext.OrganizationId != organizationId) return NotFound();
        if (!await db.Organizations.AnyAsync(x => x.Id == organizationId, cancellationToken)) return NotFound();
        organizationContext.SetOrganization(organizationId);

        return Ok(await db.Branches.AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.Name)
            .Select(x => new OrganizationStaffBranchOption(x.Id, x.Code, x.Name))
            .ToListAsync(cancellationToken));
    }

    [HttpPut("assignments/{userId:guid}")]
    public async Task<ActionResult<OrganizationStaffAssignmentResponse>> UpdateAssignment(
        Guid organizationId,
        Guid userId,
        UpdateOrganizationUserAssignmentRequest request,
        CancellationToken cancellationToken)
    {
        if (organizationContext.OrganizationId != organizationId) return NotFound();
        if (!await db.Organizations.AnyAsync(x => x.Id == organizationId, cancellationToken)) return NotFound();
        organizationContext.SetOrganization(organizationId);
        if (!await OrganizationBranchValidator.IsValidAsync(db, request.BranchId, cancellationToken))
        {
            return BadRequest("The selected branch was not found in the active organization.");
        }

        var assignment = await db.OrganizationUserAssignments
            .Include(x => x.User)
            .Include(x => x.Role)
            .Include(x => x.RoleAssignments)
            .ThenInclude(x => x.Role)
            .SingleOrDefaultAsync(
                x => x.UserId == userId && x.OrganizationId == organizationId,
                cancellationToken);
        if (assignment is null) return NotFound("Staff assignment was not found in the organization.");

        var requestedRoleIds = GetRequestedRoleIds(request.RoleIds, request.RoleId);
        if (requestedRoleIds.Length == 0)
        {
            return BadRequest("At least one organization role must be selected.");
        }
        if (requestedRoleIds.Distinct().Count() != requestedRoleIds.Length)
        {
            return BadRequest("An organization role cannot be selected more than once.");
        }

        var role = assignment.Role;
        if (role.Code == "OWNER")
        {
            if (requestedRoleIds.Length != 1 ||
                requestedRoleIds[0] != role.Id ||
                request.IsActive != assignment.IsActive)
            {
                return Conflict("The organization owner role and access status are managed by the platform.");
            }
            assignment.RoleAssignments = SynchronizeRoleAssignments(assignment, [role]);
        }
        else
        {
            var roles = await db.OrganizationRoles
                .Where(x => requestedRoleIds.Contains(x.Id) && x.OrganizationId == organizationId)
                .ToListAsync(cancellationToken);
            if (roles.Count != requestedRoleIds.Length)
            {
                return NotFound("One or more roles were not found in the organization.");
            }
            if (roles.Any(x => x.Code == "OWNER"))
            {
                return Conflict("The organization owner role can only be assigned through the owner invitation process.");
            }
            var rolesById = roles.ToDictionary(x => x.Id);
            var orderedRoles = requestedRoleIds.Select(id => rolesById[id]).ToArray();
            role = orderedRoles[0];
            assignment.RoleAssignments = SynchronizeRoleAssignments(assignment, orderedRoles);
        }

        if (request.IsActive && (!assignment.User.IsActive || !assignment.User.EmailConfirmed))
        {
            return Conflict("Only active users with verified email addresses can be given organization access.");
        }

        assignment.RoleId = role.Id;
        assignment.Role = role;
        assignment.IsActive = request.IsActive;
        assignment.BranchId = request.BranchId;
        await db.SaveChangesAsync(cancellationToken);

        return Ok(ToStaffAssignmentResponse(assignment));
    }

    [HttpPost("assignments")]
    public async Task<ActionResult<OrganizationStaffAssignmentResponse>> AddExistingStaff(
        Guid organizationId,
        AddExistingOrganizationStaffRequest request,
        CancellationToken cancellationToken)
    {
        if (organizationContext.OrganizationId != organizationId) return NotFound();
        if (!await db.Organizations.AnyAsync(x => x.Id == organizationId, cancellationToken)) return NotFound();
        organizationContext.SetOrganization(organizationId);
        if (!await OrganizationBranchValidator.IsValidAsync(db, request.BranchId, cancellationToken))
        {
            return ApiValidationResponses.FieldError(
                nameof(request.BranchId),
                "The selected branch was not found in this organization.");
        }

        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var user = await db.Users.IgnoreQueryFilters()
            .SingleOrDefaultAsync(x => x.NormalizedEmail == normalizedEmail, cancellationToken);
        if (user is null)
        {
            return ApiValidationResponses.FieldError(
                nameof(request.Email),
                "No existing staff account was found for this email address.",
                StatusCodes.Status404NotFound);
        }
        if (!user.IsActive || !user.EmailConfirmed)
        {
            return ApiValidationResponses.FieldError(
                nameof(request.Email),
                "Only active users with verified email addresses can be added.",
                StatusCodes.Status409Conflict);
        }

        var requestedRoleIds = GetRequestedRoleIds(request.RoleIds, request.RoleId);
        if (requestedRoleIds.Length == 0)
        {
            return ApiValidationResponses.FieldError(
                nameof(request.RoleIds),
                "Select at least one organization role.");
        }
        if (requestedRoleIds.Distinct().Count() != requestedRoleIds.Length)
        {
            return ApiValidationResponses.FieldError(
                nameof(request.RoleIds),
                "An organization role cannot be selected more than once.");
        }

        var roles = await db.OrganizationRoles
            .Where(x => requestedRoleIds.Contains(x.Id) && x.OrganizationId == organizationId)
            .ToListAsync(cancellationToken);
        if (roles.Count != requestedRoleIds.Length)
        {
            return ApiValidationResponses.FieldError(
                nameof(request.RoleIds),
                "One or more selected roles are no longer available.");
        }
        if (roles.Any(x => x.Code == "OWNER"))
        {
            return ApiValidationResponses.FieldError(
                nameof(request.RoleIds),
                "The organization owner role can only be assigned through the owner invitation process.",
                StatusCodes.Status409Conflict);
        }
        var rolesById = roles.ToDictionary(x => x.Id);
        var orderedRoles = requestedRoleIds.Select(id => rolesById[id]).ToArray();
        var role = orderedRoles[0];

        if (await db.OrganizationUserAssignments.IgnoreQueryFilters()
                .AnyAsync(x => x.OrganizationId == organizationId && x.UserId == user.Id, cancellationToken))
        {
            return ApiValidationResponses.FieldError(
                nameof(request.Email),
                "This staff member already has access to the organization.",
                StatusCodes.Status409Conflict);
        }

        var capacity = await OrganizationStaffSeatCapacity.GetAsync(
            db, organizationId, DateTimeOffset.UtcNow, cancellationToken);
        if (capacity is null || capacity.AvailableSeats <= 0)
        {
            return Conflict("No staff seats are available for this organization.");
        }

        var assignment = new OrganizationUserAssignment
        {
            OrganizationId = organizationId,
            UserId = user.Id,
            RoleId = role.Id,
            Role = role,
            BranchId = request.BranchId,
            IsActive = true,
            RoleAssignments = orderedRoles.Select(selectedRole => new OrganizationUserAssignmentRole
            {
                OrganizationId = organizationId,
                UserId = user.Id,
                RoleId = selectedRole.Id,
                Role = selectedRole
            }).ToArray()
        };
        db.OrganizationUserAssignments.Add(assignment);
        await db.SaveChangesAsync(cancellationToken);

        return Ok(ToStaffAssignmentResponse(assignment, user));
    }

    private static string[]? NormalizePermissions(IReadOnlyList<string>? requested)
        => OrganizationPermissionCatalog.NormalizePermissions(requested);

    private static Guid[] GetRequestedRoleIds(IReadOnlyList<Guid>? roleIds, Guid? roleId) =>
        roleIds?.ToArray() ?? (roleId is Guid id ? [id] : []);

    private static ICollection<OrganizationUserAssignmentRole> SynchronizeRoleAssignments(
        OrganizationUserAssignment assignment,
        IReadOnlyList<OrganizationRole> roles)
    {
        var selectedRoleIds = roles.Select(role => role.Id).ToHashSet();
        var existingRoles = assignment.RoleAssignments.ToDictionary(roleAssignment => roleAssignment.RoleId);
        foreach (var roleAssignment in assignment.RoleAssignments.Where(roleAssignment =>
                     !selectedRoleIds.Contains(roleAssignment.RoleId)).ToArray())
        {
            assignment.RoleAssignments.Remove(roleAssignment);
        }

        foreach (var role in roles)
        {
            if (!existingRoles.ContainsKey(role.Id))
            {
                assignment.RoleAssignments.Add(new OrganizationUserAssignmentRole
                {
                    UserId = assignment.UserId,
                    OrganizationId = assignment.OrganizationId,
                    RoleId = role.Id,
                    Assignment = assignment,
                    Role = role
                });
            }
        }

        return assignment.RoleAssignments;
    }

    private static OrganizationStaffAssignmentResponse ToStaffAssignmentResponse(
        OrganizationUserAssignment assignment,
        CredoraUser? user = null)
    {
        var assignedRoles = assignment.RoleAssignments
            .Select(roleAssignment => roleAssignment.Role)
            .Append(assignment.Role)
            .DistinctBy(role => role.Id)
            .OrderBy(role => role.Id == assignment.RoleId ? 0 : 1)
            .ThenBy(role => role.Code, StringComparer.Ordinal)
            .Select(role => new OrganizationStaffRoleSummary(role.Id, role.Code, role.Name))
            .ToArray();
        var assignedUser = user ?? assignment.User;
        var primaryRole = assignedRoles.First(role => role.Id == assignment.RoleId);

        return new OrganizationStaffAssignmentResponse(
            assignment.UserId,
            assignedUser.DisplayName,
            assignedUser.Email,
            assignment.RoleId,
            primaryRole.Code,
            primaryRole.Name,
            assignment.BranchId,
            assignment.IsActive,
            assignedUser.IsActive,
            assignedUser.EmailConfirmed,
            assignedRoles.Select(role => role.Id).ToArray(),
            assignedRoles);
    }
}
