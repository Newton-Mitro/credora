using Credora.Api.Contracts;
using Credora.Api.Authorization;
using Credora.Application.Abstractions;
using Credora.Domain.Organizations;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace Credora.Api.Controllers;

[ApiController]
[Route("api/v1/branches")]
public sealed class BranchesController(CredoraDbContext db, IOrganizationContext organization) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = PermissionCodes.BranchRead)]
    public async Task<ActionResult<IReadOnlyList<Branch>>> GetAll(CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        return await db.Branches.AsNoTracking().OrderBy(x => x.Name).ToListAsync(cancellationToken);
    }

    [HttpGet("paged")]
    [Authorize(Policy = PermissionCodes.BranchRead)]
    public async Task<ActionResult<PagedResponse<Branch>>> GetPaged(
        [FromQuery] PaginationQuery pagination,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!pagination.IsValid) return BadRequest(PaginationQuery.InvalidMessage);

        var query = db.Branches.AsNoTracking();
        var totalCount = await query.CountAsync(cancellationToken);
        var branches = await query
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Id)
            .Skip((int)pagination.Offset)
            .Take(pagination.PageSize)
            .ToListAsync(cancellationToken);

        return Ok(new PagedResponse<Branch>(branches, pagination.Page, pagination.PageSize, totalCount));
    }

    [HttpPost]
    [Authorize(Policy = PermissionCodes.BranchManage)]
    public async Task<ActionResult<Branch>> Create(CreateBranchRequest request, CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");

        var branch = new Branch
        {
            OrganizationId = organization.OrganizationId.Value,
            Code = request.Code.Trim().ToUpperInvariant(),
            Name = request.Name.Trim(),
            Address = request.Address?.Trim(),
            Phone = request.Phone?.Trim()
        };

        db.Branches.Add(branch);
        await db.SaveChangesAsync(cancellationToken);
        return Ok(branch);
    }
}
