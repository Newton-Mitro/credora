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
[Route("api/v1/accounting/account-balances")]
public sealed class AccountBalancesController(
    CredoraDbContext db,
    IOrganizationContext organization) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = PermissionCodes.JournalVouchersAccess)]
    public async Task<ActionResult<AccountBalanceResponse>> Get(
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

        var accounts = db.ChartOfAccounts.AsNoTracking()
            .Where(x => x.IsActive);
        var normalizedSearch = search?.Trim();
        if (!string.IsNullOrEmpty(normalizedSearch))
        {
            var searchText = normalizedSearch.ToLowerInvariant();
            accounts = accounts.Where(x =>
                x.Code.ToLower().Contains(searchText) ||
                x.Name.ToLower().Contains(searchText));
        }

        var entries =
            from entry in db.JournalLedgerEntries.AsNoTracking()
            join posting in db.JournalPostings.AsNoTracking()
                on new { entry.JournalPostingId, entry.OrganizationId }
                equals new { JournalPostingId = posting.Id, posting.OrganizationId }
            select new
            {
                entry,
                posting
            };

        var accountList = await accounts
            .OrderBy(x => x.Code)
            .ThenBy(x => x.Name)
            .Select(x => new
            {
                x.Id,
                x.Code,
                x.Name,
                x.AccountType,
                x.NormalBalance
            })
            .ToListAsync(cancellationToken);
        var accountIds = accountList.Select(x => x.Id).ToArray();
        var movements = await entries
            .Where(x => accountIds.Contains(x.entry.ChartOfAccountId))
            .GroupBy(x => new
            {
                x.entry.ChartOfAccountId,
                x.posting.PostingDate
            })
            .Select(group => new
            {
                AccountId = group.Key.ChartOfAccountId,
                PostingDate = group.Key.PostingDate,
                Debits = group
                    .Where(x => x.entry.Side == JournalEntrySide.Debit)
                    .Sum(x => (decimal?)x.entry.Amount) ?? 0m,
                Credits = group
                    .Where(x => x.entry.Side == JournalEntrySide.Credit)
                    .Sum(x => (decimal?)x.entry.Amount) ?? 0m
            })
            .ToListAsync(cancellationToken);
        var normalizedMovements = movements
            .Select(x => new AccountMovement(
                x.AccountId,
                x.PostingDate,
                x.Debits,
                x.Credits))
            .ToList();

        var periodEnd = toDate ?? DateOnly.MaxValue;
        var rows = accountList.Select(account =>
        {
            var accountMovements = normalizedMovements
                .Where(x => x.AccountId == account.Id)
                .ToList();
            var openingMovements = fromDate.HasValue
                ? accountMovements.Where(x => x.PostingDate < fromDate.Value).ToList()
                : new List<AccountMovement>();
            var periodMovements = accountMovements.Where(x =>
                x.PostingDate <= periodEnd &&
                (!fromDate.HasValue || x.PostingDate >= fromDate.Value));

            var openingSigned = SignedNet(openingMovements, account.NormalBalance);
            var periodDebits = periodMovements.Sum(x => x.Debits);
            var periodCredits = periodMovements.Sum(x => x.Credits);
            var closingSigned = openingSigned +
                SignedNet(periodMovements, account.NormalBalance);

            return new AccountBalanceRowResponse(
                account.Id,
                account.Code,
                account.Name,
                account.AccountType,
                account.NormalBalance,
                FormatAmount(openingSigned),
                FormatAmount(periodDebits),
                FormatAmount(periodCredits),
                FormatAmount(closingSigned));
        }).ToList();

        return Ok(new AccountBalanceResponse(rows));
    }

    private static decimal SignedNet(
        IEnumerable<AccountMovement> movements,
        NormalBalance normalBalance)
    {
        decimal debits = 0m;
        decimal credits = 0m;
        foreach (var movement in movements)
        {
            debits += movement.Debits;
            credits += movement.Credits;
        }
        var net = debits - credits;
        return normalBalance == NormalBalance.Credit ? -net : net;
    }

    private static string FormatAmount(decimal amount) =>
        amount.ToString("0.####", CultureInfo.InvariantCulture);

    private sealed record AccountMovement(
        Guid AccountId,
        DateOnly PostingDate,
        decimal Debits,
        decimal Credits);
}
