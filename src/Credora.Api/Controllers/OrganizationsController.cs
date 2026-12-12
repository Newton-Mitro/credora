using Credora.Api.Contracts;
using Credora.Api.Authorization;
using Credora.Domain.Organizations;
using Credora.Infrastructure.Data;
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
