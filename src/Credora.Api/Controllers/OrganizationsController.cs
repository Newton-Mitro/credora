using Credora.Api.Contracts;
using Credora.Api.Authorization;
using Credora.Api.Accounting;
using Credora.Api.HR;
using Credora.Domain.Organizations;
using Credora.Infrastructure.Data;
using Credora.Infrastructure.Identity;
using Credora.Infrastructure.Organization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Credora.Api.Controllers;

[ApiController]
[Authorize(Policy = PermissionCodes.PlatformAdministrator)]
[Route("api/v1/organizations")]
public sealed class OrganizationsController(
    CredoraDbContext db,
    RequestOrganizationContext organizationContext) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<Organization>>> GetAll(CancellationToken cancellationToken)
    {
        return await db.Organizations.AsNoTracking().OrderBy(x => x.Name).ToListAsync(cancellationToken);
    }

    [HttpGet("paged")]
    public async Task<ActionResult<PagedResponse<Organization>>> GetPaged(
        [FromQuery] PaginationQuery pagination,
        CancellationToken cancellationToken)
    {
        if (!pagination.IsValid) return BadRequest(PaginationQuery.InvalidMessage);

        var query = db.Organizations.AsNoTracking();
        var totalCount = await query.CountAsync(cancellationToken);
        var organizations = await query
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Id)
            .Skip((int)pagination.Offset)
            .Take(pagination.PageSize)
            .ToListAsync(cancellationToken);

        return Ok(new PagedResponse<Organization>(
            organizations,
            pagination.Page,
            pagination.PageSize,
            totalCount));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<Organization>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var organization = await db.Organizations.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        return organization is null ? NotFound() : organization;
    }

    [HttpGet("{id:guid}/owner-permissions")]
    public async Task<ActionResult<IReadOnlyList<string>>> GetOwnerPermissions(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (!await db.Organizations.AnyAsync(x => x.Id == id, cancellationToken)) return NotFound();

        organizationContext.SetOrganization(id);
        var role = await db.OrganizationRoles.IgnoreQueryFilters()
            .AsNoTracking()
            .Include(x => x.Permissions)
            .SingleOrDefaultAsync(x => x.OrganizationId == id && x.Code == "OWNER", cancellationToken);

        return Ok(role is null
            ? OrganizationPermissionCatalog.All.Order(StringComparer.Ordinal).ToArray()
            : role.Permissions.Select(x => x.PermissionCode).Order(StringComparer.Ordinal).ToArray());
    }

    [HttpPut("{id:guid}/owner-permissions")]
    public async Task<ActionResult<IReadOnlyList<string>>> UpdateOwnerPermissions(
        Guid id,
        UpdateOrganizationOwnerPermissionsRequest request,
        CancellationToken cancellationToken)
    {
        if (!await db.Organizations.AnyAsync(x => x.Id == id, cancellationToken))
        {
            return NotFound("Organization was not found.");
        }

        var permissions = OrganizationPermissionCatalog.NormalizePermissions(request.Permissions);
        if (permissions is null)
        {
            return BadRequest("One or more permissions are invalid or duplicated.");
        }

        organizationContext.SetOrganization(id);
        var ownerRole = await db.OrganizationRoles.IgnoreQueryFilters()
            .Include(x => x.Permissions)
            .SingleOrDefaultAsync(x => x.OrganizationId == id && x.Code == "OWNER", cancellationToken);
        if (ownerRole is null)
        {
            ownerRole = OrganizationPermissionCatalog.CreateOwnerRole(id);
            db.OrganizationRoles.Add(ownerRole);
        }

        var requestedPermissions = permissions.ToHashSet(StringComparer.Ordinal);
        foreach (var existingPermission in ownerRole.Permissions
                     .Where(x => !requestedPermissions.Contains(x.PermissionCode))
                     .ToArray())
        {
            ownerRole.Permissions.Remove(existingPermission);
            db.OrganizationRolePermissions.Remove(existingPermission);
        }

        var existingCodes = ownerRole.Permissions.Select(x => x.PermissionCode).ToHashSet(StringComparer.Ordinal);
        foreach (var permission in requestedPermissions.Where(x => !existingCodes.Contains(x)))
        {
            ownerRole.Permissions.Add(new OrganizationRolePermission
            {
                OrganizationId = id,
                PermissionCode = permission
            });
        }

        await db.SaveChangesAsync(cancellationToken);
        return Ok(requestedPermissions.Order(StringComparer.Ordinal).ToArray());
    }

    [HttpPost("{id:guid}/existing-owner")]
    public async Task<ActionResult<OrganizationStaffAssignmentResponse>> AddExistingOwner(
        Guid id,
        AddExistingOrganizationOwnerRequest request,
        CancellationToken cancellationToken)
    {
        await using var transaction = db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(cancellationToken)
            : null;
        if (transaction is not null &&
            !await OrganizationStaffSeatCapacity.LockOrganizationRowAsync(db, id, cancellationToken))
        {
            return NotFound("Organization was not found.");
        }

        var organization = await db.Organizations
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (organization is null) return NotFound("Organization was not found.");

        organizationContext.SetOrganization(id);
        var ownerRole = await db.OrganizationRoles.IgnoreQueryFilters()
            .SingleOrDefaultAsync(
                x => x.OrganizationId == id && x.Code == "OWNER",
                cancellationToken);
        if (ownerRole is null)
        {
            ownerRole = OrganizationPermissionCatalog.CreateOwnerRole(id);
            db.OrganizationRoles.Add(ownerRole);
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

        if (await db.OrganizationUserAssignments.IgnoreQueryFilters()
                .AnyAsync(x => x.OrganizationId == id && x.UserId == user.Id, cancellationToken))
        {
            return ApiValidationResponses.FieldError(
                nameof(request.Email),
                "This staff member already has access to the organization.",
                StatusCodes.Status409Conflict);
        }
        if (await db.OrganizationUserAssignments.IgnoreQueryFilters()
                .AnyAsync(x => x.OrganizationId == id && x.RoleId == ownerRole.Id, cancellationToken))
        {
            return Conflict("This organization already has an owner.");
        }

        var now = DateTimeOffset.UtcNow;
        if (await db.OrganizationInvitations.IgnoreQueryFilters()
                .AnyAsync(x =>
                    x.OrganizationId == id &&
                    x.RoleId == ownerRole.Id &&
                    x.AcceptedAt == null &&
                    x.RevokedAt == null &&
                    x.ExpiresAt > now,
                    cancellationToken))
        {
            return Conflict("A pending owner invitation already exists for this organization.");
        }

        var capacity = await OrganizationStaffSeatCapacity.GetAsync(
            db, id, now, cancellationToken);
        if (capacity is null || capacity.AvailableSeats <= 0)
        {
            return Conflict("No staff seats are available for this organization.");
        }

        db.OrganizationUserAssignments.Add(new OrganizationUserAssignment
        {
            OrganizationId = id,
            UserId = user.Id,
            RoleId = ownerRole.Id,
            IsActive = true,
            RoleAssignments =
            [
                new OrganizationUserAssignmentRole
                {
                    OrganizationId = id,
                    UserId = user.Id,
                    RoleId = ownerRole.Id,
                    Role = ownerRole
                }
            ]
        });
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null) await transaction.CommitAsync(cancellationToken);

        return Ok(new OrganizationStaffAssignmentResponse(
            user.Id,
            user.DisplayName,
            user.Email,
            ownerRole.Id,
            ownerRole.Code,
            ownerRole.Name,
            null,
            true,
            user.IsActive,
            user.EmailConfirmed,
            [ownerRole.Id],
            [new OrganizationStaffRoleSummary(ownerRole.Id, ownerRole.Code, ownerRole.Name)]));
    }

    [HttpPost]
    public async Task<ActionResult<Organization>> Create(CreateOrganizationRequest request, CancellationToken cancellationToken)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        if (await db.Organizations.AnyAsync(x => x.Code == code, cancellationToken))
        {
            return Conflict("An organization with this code already exists.");
        }

        var organization = new Organization
        {
            Code = code,
            Name = request.Name.Trim(),
            RegistrationNumber = request.RegistrationNumber?.Trim(),
            Address = request.Address?.Trim(),
            Phone = request.Phone?.Trim(),
            Email = request.Email?.Trim(),
            CurrencyCode = request.CurrencyCode.Trim().ToUpperInvariant(),
            StaffSeatLimit = request.StaffSeatLimit
        };

        db.Organizations.Add(organization);
        organizationContext.SetOrganization(organization.Id);
        db.OrganizationRoles.Add(OrganizationPermissionCatalog.CreateOwnerRole(organization.Id));
        db.OrganizationRoles.AddRange(DefaultOrganizationRoleCatalog.CreateForOrganization(organization.Id));
        db.ChartOfAccounts.AddRange(DefaultChartOfAccountsCatalog.CreateForOrganization(organization.Id));
        db.LeaveTypes.AddRange(DefaultLeaveTypeCatalog.CreateForOrganization(organization.Id));
        db.Branches.Add(new Branch
        {
            OrganizationId = organization.Id,
            Code = "MAIN",
            Name = "Main Branch"
        });
        await db.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = organization.Id }, organization);
    }

    [HttpPut("{id:guid}/staff-seat-limit")]
    public async Task<ActionResult<OrganizationStaffSeatCapacityResponse>> UpdateStaffSeatLimit(
        Guid id,
        UpdateOrganizationStaffSeatLimitRequest request,
        CancellationToken cancellationToken)
    {
        await using var transaction = db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(cancellationToken)
            : null;
        if (transaction is not null &&
            !await OrganizationStaffSeatCapacity.LockOrganizationRowAsync(db, id, cancellationToken))
        {
            return NotFound("Organization was not found.");
        }

        var organization = await db.Organizations.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (organization is null) return NotFound("Organization was not found.");

        organization.StaffSeatLimit = request.StaffSeatLimit;
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null) await transaction.CommitAsync(cancellationToken);

        return Ok(await OrganizationStaffSeatCapacity.GetAsync(
            db, id, DateTimeOffset.UtcNow, cancellationToken));
    }

    [HttpGet("{id:guid}/staff-seat-capacity")]
    public async Task<ActionResult<OrganizationStaffSeatCapacityResponse>> GetStaffSeatCapacity(
        Guid id,
        CancellationToken cancellationToken)
    {
        var capacity = await OrganizationStaffSeatCapacity.GetAsync(
            db, id, DateTimeOffset.UtcNow, cancellationToken);
        return capacity is null ? NotFound() : Ok(capacity);
    }
}
