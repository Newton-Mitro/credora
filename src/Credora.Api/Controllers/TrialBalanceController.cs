using System.Globalization;
using Credora.Api.Authorization;
using Credora.Api.Contracts;
using Credora.Application.Abstractions;
using Credora.Domain.Accounting;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Credora.Api.Controllers;

[ApiController]
[Route("api/v1/accounting/trial-balance")]
public sealed class TrialBalanceController(
    CredoraDbContext db,
    IOrganizationContext organization) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = PermissionCodes.JournalVouchersAccess)]
    public async Task<ActionResult<TrialBalanceResponse>> Get(
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue)
        {
            return BadRequest("X-Organization-Id is required.");
        }
        if (fromDate.HasValue && toDate.HasValue && fromDate > toDate)
        {
            return BadRequest("The start date must be on or before the end date.");
        }
        if (search?.Trim().Length > 100)
        {
            return BadRequest("Search must be at most 100 characters.");
        }

        var query =
            from entry in db.JournalLedgerEntries.AsNoTracking()
            join posting in db.JournalPostings.AsNoTracking()
                on new { entry.JournalPostingId, entry.OrganizationId }
                equals new { JournalPostingId = posting.Id, posting.OrganizationId }
            join account in db.ChartOfAccounts.AsNoTracking()
                on new { entry.ChartOfAccountId, entry.OrganizationId }
                equals new { ChartOfAccountId = account.Id, account.OrganizationId }
            select new
            {
                entry,
                posting,
                account
            };

        if (fromDate.HasValue) query = query.Where(x => x.posting.PostingDate >= fromDate.Value);
        if (toDate.HasValue) query = query.Where(x => x.posting.PostingDate <= toDate.Value);
        var normalizedSearch = search?.Trim();
        if (!string.IsNullOrEmpty(normalizedSearch))
        {
            var searchText = normalizedSearch.ToLowerInvariant();
            query = query.Where(x =>
                x.account.Code.ToLower().Contains(searchText) ||
                x.account.Name.ToLower().Contains(searchText));
        }

        var aggregated = await query
            .GroupBy(x => new
            {
                x.account.Id,
                x.account.Code,
                x.account.Name,
                x.account.AccountType,
                x.account.NormalBalance
            })
            .Select(group => new
            {
                group.Key.Id,
                group.Key.Code,
                group.Key.Name,
                group.Key.AccountType,
                group.Key.NormalBalance,
                Debits = group
                    .Where(x => x.entry.Side == JournalEntrySide.Debit)
                    .Sum(x => (decimal?)x.entry.Amount) ?? 0m,
                Credits = group
                    .Where(x => x.entry.Side == JournalEntrySide.Credit)
                    .Sum(x => (decimal?)x.entry.Amount) ?? 0m
            })
            .ToListAsync(cancellationToken);

        var rows = aggregated
            .OrderBy(x => x.Code)
            .ThenBy(x => x.Name)
            .Select(row =>
            {
                var net = row.Debits - row.Credits;
                return new TrialBalanceRowResponse(
                    row.Id,
                    row.Code,
                    row.Name,
                    row.AccountType,
                    row.NormalBalance,
                    FormatAmount(net > 0 ? net : 0m),
                    FormatAmount(net < 0 ? -net : 0m));
            })
            .ToList();
        var totalDebits = rows.Sum(row => ParseAmount(row.DebitBalance));
        var totalCredits = rows.Sum(row => ParseAmount(row.CreditBalance));

        return Ok(new TrialBalanceResponse(
            rows,
            FormatAmount(totalDebits),
            FormatAmount(totalCredits),
            totalDebits == totalCredits));
    }

    private static decimal ParseAmount(string amount) =>
        decimal.Parse(amount, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);

    private static string FormatAmount(decimal amount) =>
        amount.ToString("0.####", CultureInfo.InvariantCulture);
}
