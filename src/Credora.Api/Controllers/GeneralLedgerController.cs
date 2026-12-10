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
[Route("api/v1/accounting/general-ledger")]
public sealed class GeneralLedgerController(
    CredoraDbContext db,
    IOrganizationContext organization) : ControllerBase
{
    [HttpGet("paged")]
    [Authorize(Policy = PermissionCodes.JournalVouchersAccess)]
    public async Task<ActionResult<GeneralLedgerResponse>> GetPaged(
        [FromQuery] PaginationQuery pagination,
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!pagination.IsValid) return BadRequest(PaginationQuery.InvalidMessage);
        if (fromDate.HasValue && toDate.HasValue && fromDate > toDate)
        {
            return BadRequest("The start date must be on or before the end date.");
        }
        if (pagination.Search?.Trim().Length > 100)
        {
            return BadRequest("Search must be at most 100 characters.");
        }

        var query =
            from entry in db.JournalLedgerEntries.AsNoTracking()
            join posting in db.JournalPostings.AsNoTracking()
                on new { entry.JournalPostingId, entry.OrganizationId }
                equals new { JournalPostingId = posting.Id, posting.OrganizationId }
            join voucher in db.JournalVouchers.AsNoTracking()
                on new { posting.JournalVoucherId, posting.OrganizationId }
                equals new { JournalVoucherId = voucher.Id, voucher.OrganizationId }
            join account in db.ChartOfAccounts.AsNoTracking()
                on new { entry.ChartOfAccountId, entry.OrganizationId }
                equals new { ChartOfAccountId = account.Id, account.OrganizationId }
            select new { Entry = entry, Posting = posting, Voucher = voucher, Account = account };

        if (fromDate.HasValue) query = query.Where(x => x.Posting.PostingDate >= fromDate.Value);
        if (toDate.HasValue) query = query.Where(x => x.Posting.PostingDate <= toDate.Value);
        var search = pagination.Search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            var normalizedSearch = search.ToLowerInvariant();
            query = query.Where(x =>
                x.Account.Code.ToLower().Contains(normalizedSearch) ||
                x.Account.Name.ToLower().Contains(normalizedSearch) ||
                x.Voucher.Description.ToLower().Contains(normalizedSearch) ||
                (x.Voucher.Reference != null && x.Voucher.Reference.ToLower().Contains(normalizedSearch)));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var totalDebits = await query
            .Where(x => x.Entry.Side == JournalEntrySide.Debit)
            .Select(x => (decimal?)x.Entry.Amount)
            .SumAsync(cancellationToken) ?? 0m;
        var totalCredits = await query
            .Where(x => x.Entry.Side == JournalEntrySide.Credit)
            .Select(x => (decimal?)x.Entry.Amount)
            .SumAsync(cancellationToken) ?? 0m;
        var rows = await query
            .OrderByDescending(x => x.Posting.PostingDate)
            .ThenByDescending(x => x.Voucher.TransactionDate)
            .ThenBy(x => x.Voucher.Id)
            .ThenBy(x => x.Entry.Id)
            .Skip((int)pagination.Offset)
            .Take(pagination.PageSize)
            .Select(x => new
            {
                x.Entry.Id,
                JournalVoucherId = x.Voucher.Id,
                x.Voucher.TransactionDate,
                x.Posting.PostingDate,
                VoucherDescription = x.Voucher.Description,
                x.Voucher.Reference,
                x.Voucher.CurrencyCode,
                AccountCode = x.Account.Code,
                AccountName = x.Account.Name,
                x.Entry.Side,
                x.Entry.Amount
            })
            .ToListAsync(cancellationToken);

        return Ok(new GeneralLedgerResponse(
            new PagedResponse<GeneralLedgerEntryResponse>(
                rows.Select(row => new GeneralLedgerEntryResponse(
                    row.Id,
                    row.JournalVoucherId,
                    row.TransactionDate,
                    row.PostingDate,
                    row.VoucherDescription,
                    row.Reference,
                    row.CurrencyCode,
                    row.AccountCode,
                    row.AccountName,
                    row.Side.ToString(),
                    FormatAmount(row.Amount))).ToList(),
                pagination.Page,
                pagination.PageSize,
                totalCount),
            FormatAmount(totalDebits),
            FormatAmount(totalCredits)));
    }

    private static string FormatAmount(decimal amount) =>
        amount.ToString("0.####", CultureInfo.InvariantCulture);
}
