using Credora.Api.Contracts;
using Credora.Api;
using Credora.Api.Authorization;
using Credora.Application.Abstractions;
using Credora.Domain.Customers;
using Credora.Domain.Deposits;
using Credora.Domain.Memberships;
using Credora.Domain.Organizations;
using Credora.Domain.Shares;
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
    public async Task<ActionResult<IReadOnlyList<MemberResponse>>> GetAll(CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        var members = await db.Members.AsNoTracking()
            .Include(x => x.Customer)
            .OrderBy(x => x.MemberNumber)
            .ToListAsync(cancellationToken);
        return Ok(members.Select(ToMemberResponse).ToList());
    }

    [HttpGet("paged")]
    [Authorize(Policy = PermissionCodes.MemberRead)]
    public async Task<ActionResult<PagedResponse<MemberResponse>>> GetPaged(
        [FromQuery] PaginationQuery pagination,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!pagination.IsValid) return BadRequest(PaginationQuery.InvalidMessage);

        var query = db.Members.AsNoTracking();
        var totalCount = await query.CountAsync(cancellationToken);
        var members = await query
            .Include(x => x.Customer)
            .OrderBy(x => x.MemberNumber)
            .ThenBy(x => x.Id)
            .Skip((int)pagination.Offset)
            .Take(pagination.PageSize)
            .ToListAsync(cancellationToken);

        return Ok(new PagedResponse<MemberResponse>(
            members.Select(ToMemberResponse).ToList(),
            pagination.Page,
            pagination.PageSize,
            totalCount));
    }

    private static MemberResponse ToMemberResponse(Member member)
    {
        var customerName = member.Customer.CustomerType == CustomerType.Organization
            ? member.Customer.OrganizationName
            : string.Join(' ', new[] { member.Customer.FirstName, member.Customer.LastName }
                .Where(name => !string.IsNullOrWhiteSpace(name)));

        return new MemberResponse(
            member.Id,
            member.OrganizationId,
            member.CustomerId,
            string.IsNullOrWhiteSpace(customerName) ? "Unknown customer" : customerName,
            member.MemberNumber,
            member.Status,
            member.ActivatedAt,
            member.CreatedAt,
            member.UpdatedAt,
            member.CreatedById,
            member.UpdatedById);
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
                  member.Status == MemberStatus.Active
            select new
            {
                member.Id,
                member.CustomerId,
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

        var depositAccounts = await db.DepositAccounts.AsNoTracking()
            .Where(x => x.OrganizationId == organization.OrganizationId.Value &&
                        x.CustomerId == record.CustomerId &&
                        x.Status == DepositAccountStatus.Active)
            .Select(x => new
            {
                x.Id,
                x.AccountReference,
                ProductName = x.Product.Name,
                x.CurrencyCode,
                x.OpeningBalance
            })
            .OrderBy(x => x.AccountReference)
            .ToListAsync(cancellationToken);
        var depositAccountIds = depositAccounts.Select(x => x.Id).ToArray();
        var depositBalanceChanges = await db.DepositCashTransactions
            .Where(x => depositAccountIds.Contains(x.DepositAccountId) &&
                        x.Status == DepositCashTransactionStatus.Posted)
            .GroupBy(x => x.DepositAccountId)
            .Select(group => new
            {
                AccountId = group.Key,
                BalanceChange = group.Sum(x =>
                    x.Type == DepositCashTransactionType.Deposit ? x.Amount : -x.Amount)
            })
            .ToDictionaryAsync(x => x.AccountId, x => x.BalanceChange, cancellationToken);

        var shareAccounts = await db.ShareAccounts.AsNoTracking()
            .Where(x => x.OrganizationId == organization.OrganizationId.Value &&
                        x.MemberId == record.Id)
            .Select(x => new
            {
                x.Id,
                x.AccountReference,
                ProductName = x.ShareProduct!.Name,
                x.CurrencyCode
            })
            .OrderBy(x => x.AccountReference)
            .ToListAsync(cancellationToken);
        var shareAccountIds = shareAccounts.Select(x => x.Id).ToArray();
        var shareBalances = await db.SharePurchaseTransactions
            .Where(x => shareAccountIds.Contains(x.ShareAccountId) &&
                        x.Status == SharePurchaseStatus.Posted)
            .GroupBy(x => x.ShareAccountId)
            .Select(group => new { AccountId = group.Key, Balance = group.Sum(x => x.Amount) })
            .ToDictionaryAsync(x => x.AccountId, x => x.Balance, cancellationToken);

        var accounts = depositAccounts
            .Select(x => new MemberCertificateAccountResponse(
                "Deposit",
                x.AccountReference,
                x.ProductName,
                x.CurrencyCode,
                x.OpeningBalance + depositBalanceChanges.GetValueOrDefault(x.Id)))
            .Concat(shareAccounts.Select(x => new MemberCertificateAccountResponse(
                "Share",
                x.AccountReference,
                x.ProductName,
                x.CurrencyCode,
                shareBalances.GetValueOrDefault(x.Id))))
            .OrderBy(x => x.AccountType)
            .ThenBy(x => x.AccountReference)
            .ToList();

        return Ok(new MemberCertificateResponse(
            record.OrganizationName,
            record.OrganizationCode,
            record.OrganizationRegistrationNumber,
            record.OrganizationAddress,
            memberName,
            record.MemberNumber,
            record.ActivatedAt,
            DateTimeOffset.UtcNow,
            accounts));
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
            .ToListAsync(cancellationToken);
        var userDisplayNames = await UserDisplayNameResolver.LoadAsync(
            db,
            accounts.Select(x => (Guid?)x.UserId),
            cancellationToken);
        return Ok(accounts.Select(account => new MemberPortalAccountSummary(
            account.MemberId,
            account.UserId,
            account.IsActive,
            userDisplayNames.GetValueOrDefault(account.UserId))).ToList());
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
