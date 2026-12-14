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
    public async Task<ActionResult<IReadOnlyList<OrganizationStaffAssignmentResponse>>> GetAssignments(
        Guid organizationId,
        CancellationToken cancellationToken)
    {
        if (organizationContext.OrganizationId != organizationId) return NotFound();
        if (!await db.Organizations.AnyAsync(x => x.Id == organizationId, cancellationToken)) return NotFound();
        organizationContext.SetOrganization(organizationId);

        var assignments = await db.OrganizationUserAssignments.AsNoTracking()
            .Where(x => x.OrganizationId == organizationId)
            .OrderBy(x => x.User.DisplayName)
            .Select(x => new OrganizationStaffAssignmentResponse(
                x.UserId,
                x.User.DisplayName,
                x.User.Email,
                x.RoleId,
                x.Role.Code,
                x.Role.Name,
                x.BranchId,
                x.IsActive,
                x.User.IsActive,
                x.User.EmailConfirmed))
            .ToListAsync(cancellationToken);
        return Ok(assignments);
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
            .SingleOrDefaultAsync(
                x => x.UserId == userId && x.OrganizationId == organizationId,
                cancellationToken);
        if (assignment is null) return NotFound("Staff assignment was not found in the organization.");

        var role = assignment.Role;
        if (role.Code == "OWNER")
        {
            if (request.RoleId != role.Id || request.IsActive != assignment.IsActive)
            {
                return Conflict("The organization owner role and access status are managed by the platform.");
            }
        }
        else
        {
            role = await db.OrganizationRoles.SingleOrDefaultAsync(
                x => x.Id == request.RoleId && x.OrganizationId == organizationId,
                cancellationToken);
            if (role is null) return NotFound("Role was not found in the organization.");
            if (role.Code == "OWNER")
            {
                return Conflict("The organization owner role can only be assigned through the owner invitation process.");
            }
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

        return Ok(new OrganizationStaffAssignmentResponse(
            assignment.UserId,
            assignment.User.DisplayName,
            assignment.User.Email,
            role.Id,
            role.Code,
            role.Name,
            assignment.BranchId,
            assignment.IsActive,
            assignment.User.IsActive,
            assignment.User.EmailConfirmed));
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
            return BadRequest("The selected branch was not found in the active organization.");
        }

        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var user = await db.Users.IgnoreQueryFilters()
            .SingleOrDefaultAsync(x => x.NormalizedEmail == normalizedEmail, cancellationToken);
        if (user is null) return NotFound("No existing staff account was found for this email address.");
        if (!user.IsActive || !user.EmailConfirmed)
        {
            return Conflict("Only active users with verified email addresses can be added to an organization.");
        }

        var role = await db.OrganizationRoles.SingleOrDefaultAsync(
            x => x.Id == request.RoleId && x.OrganizationId == organizationId,
            cancellationToken);
        if (role is null) return NotFound("Role was not found in the organization.");
        if (role.Code == "OWNER")
        {
            return Conflict("The organization owner role can only be assigned through the owner invitation process.");
        }

        if (await db.OrganizationUserAssignments.IgnoreQueryFilters()
                .AnyAsync(x => x.OrganizationId == organizationId && x.UserId == user.Id, cancellationToken))
        {
            return Conflict("This staff member already has an assignment in the organization.");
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
            BranchId = request.BranchId,
            IsActive = true
        };
        db.OrganizationUserAssignments.Add(assignment);
        await db.SaveChangesAsync(cancellationToken);

        return Ok(new OrganizationStaffAssignmentResponse(
            user.Id,
            user.DisplayName,
            user.Email,
            role.Id,
            role.Code,
            role.Name,
            assignment.BranchId,
            true,
            user.IsActive,
            user.EmailConfirmed));
    }

    private static string[]? NormalizePermissions(IReadOnlyList<string>? requested)
        => OrganizationPermissionCatalog.NormalizePermissions(requested);
}
