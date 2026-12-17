using Credora.Api.Contracts;
using Credora.Api.Authorization;
using Credora.Application.Abstractions;
using Credora.Domain.Accounting;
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
    [Authorize(Policy = PermissionCodes.BranchReadAccess)]
    public async Task<ActionResult<IReadOnlyList<Branch>>> GetAll(CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        return await db.Branches.AsNoTracking().OrderBy(x => x.Name).ToListAsync(cancellationToken);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = PermissionCodes.BranchReadAccess)]
    public async Task<ActionResult<Branch>> Get(Guid id, CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");

        var branch = await db.Branches.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        return branch is null ? NotFound() : Ok(branch);
    }

    [HttpGet("paged")]
    [Authorize(Policy = PermissionCodes.BranchReadAccess)]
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

        var code = request.Code.Trim().ToUpperInvariant();
        if (await db.Branches.AnyAsync(x => x.Code == code, cancellationToken))
            return Conflict("A branch with this code already exists in the organization.");

        if (request.CashAccountId.HasValue &&
            !await HasEligibleAccountAsync(request.CashAccountId.Value, ChartAccountType.Asset, cancellationToken))
        {
            return BadRequest("The branch cash account must be an active, posting-enabled asset account in this organization.");
        }

        var branch = new Branch
        {
            OrganizationId = organization.OrganizationId.Value,
            Code = code,
            Name = request.Name.Trim(),
            CashAccountId = request.CashAccountId,
            Address = request.Address?.Trim(),
            Phone = request.Phone?.Trim()
        };

        db.Branches.Add(branch);
        await db.SaveChangesAsync(cancellationToken);
        return Ok(branch);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = PermissionCodes.BranchManage)]
    public async Task<ActionResult<Branch>> Update(
        Guid id,
        UpdateBranchRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");

        var branch = await db.Branches.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (branch is null) return NotFound();

        var code = request.Code.Trim().ToUpperInvariant();
        if (await db.Branches.AnyAsync(x => x.Id != id && x.Code == code, cancellationToken))
            return Conflict("A branch with this code already exists in the organization.");

        branch.Code = code;
        branch.Name = request.Name.Trim();
        branch.Address = request.Address?.Trim();
        branch.Phone = request.Phone?.Trim();
        branch.IsActive = request.IsActive;

        await db.SaveChangesAsync(cancellationToken);
        return Ok(branch);
    }

    [HttpPut("{id:guid}/cash-account")]
    [Authorize(Policy = PermissionCodes.BranchManage)]
    public async Task<ActionResult<Branch>> SetCashAccount(
        Guid id,
        SetBranchCashAccountRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (request.CashAccountId.HasValue &&
            !await HasEligibleAccountAsync(request.CashAccountId.Value, ChartAccountType.Asset, cancellationToken))
        {
            return BadRequest("The branch cash account must be an active, posting-enabled asset account in this organization.");
        }

        var branch = await db.Branches.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (branch is null) return NotFound();
        branch.CashAccountId = request.CashAccountId;
        await db.SaveChangesAsync(cancellationToken);
        return Ok(branch);
    }

    private Task<bool> HasEligibleAccountAsync(
        Guid accountId,
        ChartAccountType accountType,
        CancellationToken cancellationToken) =>
        db.ChartOfAccounts.AnyAsync(
            account => account.Id == accountId &&
                       account.IsActive &&
                       account.AllowDirectPosting &&
                       account.AccountType == accountType,
            cancellationToken);
}
