using Credora.Api.Contracts;
using Credora.Api.Authorization;
using Credora.Application.Abstractions;
using Credora.Domain.Customers;
using Credora.Domain.Memberships;
using Credora.Domain.Organizations;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Credora.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace Credora.Api.Controllers;

[ApiController]
[Route("api/v1/members")]
public sealed class MembersController(
    CredoraDbContext db,
    IOrganizationContext organization,
    UserManager<CredoraUser> users) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = PermissionCodes.MemberRead)]
    public async Task<ActionResult<IReadOnlyList<Member>>> GetAll(CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        return await db.Members.AsNoTracking().OrderBy(x => x.MemberNumber).ToListAsync(cancellationToken);
    }

    [HttpGet("paged")]
    [Authorize(Policy = PermissionCodes.MemberRead)]
    public async Task<ActionResult<PagedResponse<Member>>> GetPaged(
        [FromQuery] PaginationQuery pagination,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!pagination.IsValid) return BadRequest(PaginationQuery.InvalidMessage);

        var query = db.Members.AsNoTracking();
        var totalCount = await query.CountAsync(cancellationToken);
        var members = await query
            .OrderBy(x => x.MemberNumber)
            .ThenBy(x => x.Id)
            .Skip((int)pagination.Offset)
            .Take(pagination.PageSize)
            .ToListAsync(cancellationToken);

        return Ok(new PagedResponse<Member>(members, pagination.Page, pagination.PageSize, totalCount));
    }

    [HttpGet("{id:guid}/certificate")]
    [Authorize(Policy = PermissionCodes.MemberCertificateReadAccess)]
    public async Task<ActionResult<MemberCertificateResponse>> GetCertificate(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");

        var record = await (
            from member in db.Members.AsNoTracking()
            join customer in db.Customers.AsNoTracking()
                on new { member.CustomerId, member.OrganizationId } equals new { CustomerId = customer.Id, customer.OrganizationId }
            join organizationRecord in db.Organizations.AsNoTracking()
                on member.OrganizationId equals organizationRecord.Id
            where member.Id == id &&
                  member.OrganizationId == organization.OrganizationId.Value &&
                  member.Status == MemberStatus.Active &&
                  organizationRecord.Status == OrganizationStatus.Active
            select new
            {
                member.MemberNumber,
                member.ActivatedAt,
                customer.CustomerType,
                CustomerOrganizationName = customer.OrganizationName,
                customer.FirstName,
                customer.LastName,
                OrganizationName = organizationRecord.Name,
                OrganizationCode = organizationRecord.Code,
                OrganizationRegistrationNumber = organizationRecord.RegistrationNumber,
                OrganizationAddress = organizationRecord.Address
            }).FirstOrDefaultAsync(cancellationToken);

        if (record is null) return NotFound("An active member was not found in the selected organization.");

        var memberName = record.CustomerType == CustomerType.Organization
            ? record.CustomerOrganizationName ?? "Unnamed organization"
            : string.Join(" ", new[] { record.FirstName, record.LastName }.Where(x => !string.IsNullOrWhiteSpace(x)));
        if (string.IsNullOrWhiteSpace(memberName)) memberName = "Unnamed member";

        return Ok(new MemberCertificateResponse(
            record.OrganizationName,
            record.OrganizationCode,
            record.OrganizationRegistrationNumber,
            record.OrganizationAddress,
            memberName,
            record.MemberNumber,
            record.ActivatedAt,
            DateTimeOffset.UtcNow));
    }

    [HttpGet("portal-accounts")]
    [Authorize(Policy = PermissionCodes.MemberManage)]
    public async Task<ActionResult<IReadOnlyList<MemberPortalAccountSummary>>> GetPortalAccounts(
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue)
            return BadRequest("X-Organization-Id is required.");

        var accounts = await db.MemberPortalAccounts.AsNoTracking()
            .Where(x => x.OrganizationId == organization.OrganizationId.Value)
            .OrderBy(x => x.MemberId)
            .Select(x => new MemberPortalAccountSummary(x.MemberId, x.UserId, x.IsActive))
            .ToListAsync(cancellationToken);
        return Ok(accounts);
    }

    [HttpPost("{id:guid}/portal-account")]
    [Authorize(Policy = PermissionCodes.MemberManage)]
    public async Task<IActionResult> ProvisionPortalAccount(
        Guid id,
        ProvisionMemberPortalRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue)
            return BadRequest("X-Organization-Id is required.");

        var member = await db.Members
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id && x.Status == MemberStatus.Active, cancellationToken);
        if (member is null)
            return NotFound("An active member was not found.");
        var user = await users.FindByIdAsync(request.UserId.ToString());
        if (user is null || !user.IsActive || !user.EmailConfirmed)
            return Conflict("The user must be active and have a confirmed email address.");

        var existing = await db.MemberPortalAccounts.IgnoreQueryFilters()
            .SingleOrDefaultAsync(
                x => x.OrganizationId == organization.OrganizationId.Value &&
                     (x.UserId == request.UserId || x.MemberId == id),
                cancellationToken);
        if (existing is not null)
        {
            if (existing.UserId == request.UserId &&
                existing.MemberId == id &&
                existing.CustomerId == member.CustomerId)
                return Ok(existing);
            return Conflict("The user or member is already linked to another portal account.");
        }

        var portalAccount = new MemberPortalAccount
        {
            OrganizationId = organization.OrganizationId.Value,
            UserId = request.UserId,
            CustomerId = member.CustomerId,
            MemberId = member.Id,
            IsActive = true
        };
        db.MemberPortalAccounts.Add(portalAccount);
        await db.SaveChangesAsync(cancellationToken);
        return Ok(portalAccount);
    }

    [HttpPost]
    [Authorize(Policy = PermissionCodes.MemberManage)]
    public IActionResult Activate(ActivateMemberRequest request)
    {
        return StatusCode(StatusCodes.Status410Gone,
            "Direct member activation is disabled. Eligible membership applications are finalized and activated through the membership workflow.");
    }
}
