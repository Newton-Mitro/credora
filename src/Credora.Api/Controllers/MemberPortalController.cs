using System.Globalization;
using Credora.Api.Contracts;
using Credora.Application.Abstractions;
using Credora.Domain.Deposits;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Credora.Api.Controllers;

[ApiController]
[Route("api/v1/member")]
public sealed class MemberPortalController(
    CredoraDbContext db,
    ICurrentActorContext actor) : ControllerBase
{
    [HttpGet("profile")]
    [Authorize(Policy = "MemberPortal")]
    public async Task<ActionResult<MemberProfileResponse>> Profile(CancellationToken cancellationToken)
    {
        var account = await ResolveAccountAsync(cancellationToken);
        if (account is null) return Forbid();

        var record = await (
            from member in db.Members.IgnoreQueryFilters()
            join customer in db.Customers.IgnoreQueryFilters()
                on new { member.CustomerId, member.OrganizationId }
                equals new { CustomerId = customer.Id, customer.OrganizationId }
            join organization in db.Organizations.IgnoreQueryFilters()
                on member.OrganizationId equals organization.Id
            where member.Id == account.MemberId &&
                  member.OrganizationId == account.OrganizationId &&
                  member.Status == Domain.Memberships.MemberStatus.Active
            select new
            {
                member.Id,
                member.CustomerId,
                member.MemberNumber,
                customer.CustomerType,
                customer.FirstName,
                customer.LastName,
                customer.OrganizationName,
                organization.Name
            }).FirstOrDefaultAsync(cancellationToken);
        if (record is null) return NotFound("Active membership not found.");

        var name = record.CustomerType == Domain.Customers.CustomerType.Organization
            ? record.OrganizationName ?? "Unnamed organization"
            : string.Join(" ", new[] { record.FirstName, record.LastName }.Where(x => !string.IsNullOrWhiteSpace(x)));
        return Ok(new MemberProfileResponse(
            record.Id,
            record.CustomerId,
            record.MemberNumber,
            string.IsNullOrWhiteSpace(name) ? "Unnamed member" : name,
            record.Name));
    }

    [HttpGet("deposit-accounts")]
    [Authorize(Policy = "MemberPortal")]
    public async Task<ActionResult<IReadOnlyList<MemberDepositAccountResponse>>> DepositAccounts(
        CancellationToken cancellationToken)
    {
        var account = await ResolveAccountAsync(cancellationToken);
        if (account is null) return Forbid();

        var accounts = await db.DepositAccounts.IgnoreQueryFilters()
            .Include(x => x.Product)
            .Where(x => x.OrganizationId == account.OrganizationId &&
                        x.CustomerId == account.CustomerId)
            .ToListAsync(cancellationToken);
        var responses = new List<MemberDepositAccountResponse>();
        foreach (var deposit in accounts)
        {
            var balance = deposit.OpeningBalance;
            var deposits = await db.DepositCashTransactions.IgnoreQueryFilters()
                .Where(x => x.OrganizationId == account.OrganizationId &&
                            x.DepositAccountId == deposit.Id &&
                            x.Status == DepositCashTransactionStatus.Posted &&
                            x.Type == DepositCashTransactionType.Deposit)
                .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;
            var withdrawals = await db.DepositCashTransactions.IgnoreQueryFilters()
                .Where(x => x.OrganizationId == account.OrganizationId &&
                            x.DepositAccountId == deposit.Id &&
                            x.Status == DepositCashTransactionStatus.Posted &&
                            x.Type == DepositCashTransactionType.Withdrawal)
                .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;
            balance += deposits - withdrawals;
            responses.Add(new MemberDepositAccountResponse(
                deposit.Id,
                deposit.AccountReference,
                deposit.Product.Name,
                deposit.CurrencyCode,
                deposit.Status,
                FormatAmount(balance)));
        }
        return Ok(responses);
    }

    [HttpGet("deposit-accounts/{id:guid}/statement")]
    [Authorize(Policy = "MemberPortal")]
    public async Task<ActionResult<IReadOnlyList<MemberDepositTransactionResponse>>> Statement(
        Guid id,
        CancellationToken cancellationToken)
    {
        var account = await ResolveAccountAsync(cancellationToken);
        if (account is null) return Forbid();

        var belongsToMember = await db.DepositAccounts.IgnoreQueryFilters()
            .AnyAsync(x => x.Id == id &&
                           x.OrganizationId == account.OrganizationId &&
                           x.CustomerId == account.CustomerId,
                cancellationToken);
        if (!belongsToMember) return NotFound();

        var transactions = await db.DepositCashTransactions.IgnoreQueryFilters()
            .Where(x => x.OrganizationId == account.OrganizationId &&
                        x.DepositAccountId == id)
            .OrderByDescending(x => x.RecordedAt)
            .Take(500)
            .Select(x => new MemberDepositTransactionResponse(
                x.Id,
                x.RecordedAt,
                x.Type.ToString(),
                FormatAmount(x.Amount),
                x.Reference,
                x.Status.ToString()))
            .ToListAsync(cancellationToken);
        return Ok(transactions);
    }

    [HttpGet("loans")]
    [Authorize(Policy = "MemberPortal")]
    public async Task<ActionResult<IReadOnlyList<MemberLoanSummaryResponse>>> Loans(
        CancellationToken cancellationToken)
    {
        var account = await ResolveAccountAsync(cancellationToken);
        if (account is null) return Forbid();

        var applications = await db.LoanApplications.IgnoreQueryFilters()
            .Include(x => x.Sanction)
            .Include(x => x.DisbursementRecord)
            .Where(x => x.OrganizationId == account.OrganizationId &&
                        x.CustomerId == account.CustomerId)
            .OrderByDescending(x => x.CreatedAt)
            .Take(500)
            .ToListAsync(cancellationToken);
        return Ok(applications.Select(x => new MemberLoanSummaryResponse(
            x.Id,
            x.ApplicationNumber,
            x.Status,
            FormatAmount(x.RequestedAmount),
            x.CurrencyCode,
            x.Sanction is null ? null : FormatAmount(x.Sanction.SanctionedAmount),
            x.DisbursementRecord is null ? null : FormatAmount(x.DisbursementRecord.Amount))).ToList());
    }

    private async Task<Domain.Memberships.MemberPortalAccount?> ResolveAccountAsync(
        CancellationToken cancellationToken)
    {
        if (!actor.UserId.HasValue ||
            !Guid.TryParse(Request.Headers["X-Organization-Id"], out var organizationId))
            return null;
        return await db.MemberPortalAccounts.IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.UserId == actor.UserId.Value &&
                     x.OrganizationId == organizationId &&
                     x.IsActive,
                cancellationToken);
    }

    private static string FormatAmount(decimal amount) =>
        amount.ToString("0.0####", CultureInfo.InvariantCulture);
}
