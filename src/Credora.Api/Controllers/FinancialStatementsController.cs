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
[Route("api/v1/accounting/financial-statements")]
public sealed class FinancialStatementsController(
    CredoraDbContext db,
    IOrganizationContext organization) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = PermissionCodes.JournalVouchersAccess)]
    public async Task<ActionResult<FinancialStatementResponse>> Get(
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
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

        var periodStart = fromDate;
        var periodEnd = toDate ?? DateOnly.MaxValue;

        var entries =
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

        var allThroughPeriodEnd = entries.Where(x => x.posting.PostingDate <= periodEnd);
        var balanceRows = await allThroughPeriodEnd
            .GroupBy(x => new
            {
                x.account.Id,
                x.account.Code,
                x.account.Name,
                x.account.AccountType
            })
            .Select(group => new
            {
                group.Key.Id,
                group.Key.Code,
                group.Key.Name,
                group.Key.AccountType,
                Debits = group
                    .Where(x => x.entry.Side == JournalEntrySide.Debit)
                    .Sum(x => (decimal?)x.entry.Amount) ?? 0m,
                Credits = group
                    .Where(x => x.entry.Side == JournalEntrySide.Credit)
                    .Sum(x => (decimal?)x.entry.Amount) ?? 0m
            })
            .ToListAsync(cancellationToken);

        var periodEntries = periodStart.HasValue
            ? entries.Where(x => x.posting.PostingDate >= periodStart.Value &&
                                 x.posting.PostingDate <= periodEnd)
            : entries.Where(x => x.posting.PostingDate <= periodEnd);
        var incomeRows = await periodEntries
            .Where(x => x.account.AccountType == ChartAccountType.Income ||
                        x.account.AccountType == ChartAccountType.Expense)
            .GroupBy(x => new
            {
                x.account.Id,
                x.account.Code,
                x.account.Name,
                x.account.AccountType
            })
            .Select(group => new
            {
                group.Key.Id,
                group.Key.Code,
                group.Key.Name,
                group.Key.AccountType,
                Debits = group
                    .Where(x => x.entry.Side == JournalEntrySide.Debit)
                    .Sum(x => (decimal?)x.entry.Amount) ?? 0m,
                Credits = group
                    .Where(x => x.entry.Side == JournalEntrySide.Credit)
                    .Sum(x => (decimal?)x.entry.Amount) ?? 0m
            })
            .ToListAsync(cancellationToken);

        var income = incomeRows
            .Where(x => x.AccountType == ChartAccountType.Income)
            .Select(x => new FinancialStatementAccountLine(
                x.Id,
                x.Code,
                x.Name,
                FormatAmount(x.Credits - x.Debits)))
            .OrderBy(x => x.AccountCode)
            .ToList();
        var expenses = incomeRows
            .Where(x => x.AccountType == ChartAccountType.Expense)
            .Select(x => new FinancialStatementAccountLine(
                x.Id,
                x.Code,
                x.Name,
                FormatAmount(x.Debits - x.Credits)))
            .OrderBy(x => x.AccountCode)
            .ToList();
        var totalIncome = income.Sum(x => ParseAmount(x.Amount));
        var totalExpenses = expenses.Sum(x => ParseAmount(x.Amount));
        var netIncome = totalIncome - totalExpenses;

        var assets = balanceRows
            .Where(x => x.AccountType == ChartAccountType.Asset)
            .Select(x => new FinancialStatementAccountLine(
                x.Id,
                x.Code,
                x.Name,
                FormatAmount(x.Debits - x.Credits)))
            .OrderBy(x => x.AccountCode)
            .ToList();
        var liabilities = balanceRows
            .Where(x => x.AccountType == ChartAccountType.Liability)
            .Select(x => new FinancialStatementAccountLine(
                x.Id,
                x.Code,
                x.Name,
                FormatAmount(x.Credits - x.Debits)))
            .OrderBy(x => x.AccountCode)
            .ToList();
        var equity = balanceRows
            .Where(x => x.AccountType == ChartAccountType.Equity)
            .Select(x => new FinancialStatementAccountLine(
                x.Id,
                x.Code,
                x.Name,
                FormatAmount(x.Credits - x.Debits)))
            .OrderBy(x => x.AccountCode)
            .ToList();

        var totalAssets = assets.Sum(x => ParseAmount(x.Amount));
        var totalLiabilities = liabilities.Sum(x => ParseAmount(x.Amount));
        var totalEquity = equity.Sum(x => ParseAmount(x.Amount));
        var totalLiabilitiesAndEquity = totalLiabilities + totalEquity + netIncome;

        return Ok(new FinancialStatementResponse(
            new IncomeStatementResponse(
                income,
                expenses,
                FormatAmount(totalIncome),
                FormatAmount(totalExpenses),
                FormatAmount(netIncome)),
            new BalanceSheetResponse(
                assets,
                liabilities,
                equity,
                FormatAmount(totalAssets),
                FormatAmount(totalLiabilities),
                FormatAmount(totalEquity),
                FormatAmount(netIncome),
                totalAssets == totalLiabilitiesAndEquity)));
    }

    private static decimal ParseAmount(string amount) =>
        decimal.Parse(amount, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);

    private static string FormatAmount(decimal amount) =>
        amount.ToString("0.####", CultureInfo.InvariantCulture);
}
