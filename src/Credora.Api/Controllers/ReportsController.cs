using System.Globalization;
using System.Text;
using Credora.Api.Authorization;
using Credora.Api.Contracts;
using Credora.Application.Abstractions;
using Credora.Domain.Accounting;
using Credora.Domain.HR;
using Credora.Domain.Loans;
using Credora.Domain.Memberships;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Credora.Api.Controllers;

[ApiController]
[Route("api/v1/reports")]
public sealed class ReportsController(
    CredoraDbContext db,
    IOrganizationContext organization) : ControllerBase
{
    [HttpGet("dashboard")]
    [Authorize(Policy = PermissionCodes.ReportAccess)]
    public async Task<ActionResult<DashboardReportResponse>> Dashboard(CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue)
            return BadRequest("X-Organization-Id is required.");

        var branchCount = await db.Branches.CountAsync(cancellationToken);
        var customerCount = await db.Customers.CountAsync(cancellationToken);
        var activeMemberCount = await db.Members.CountAsync(
            x => x.Status == MemberStatus.Active,
            cancellationToken);
        var depositAccountCount = await db.DepositAccounts.CountAsync(cancellationToken);
        var loanApplicationCount = await db.LoanApplications.CountAsync(cancellationToken);
        var employeeCount = await db.Employees.CountAsync(
            x => x.Status == EmployeeStatus.Active,
            cancellationToken);
        var pendingPayrollCount = await db.PayrollRuns.CountAsync(
            x => x.Status == PayrollRunStatus.Draft || x.Status == PayrollRunStatus.Submitted,
            cancellationToken);

        var debits = await db.JournalLedgerEntries
            .Where(x => x.Side == JournalEntrySide.Debit)
            .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;
        var credits = await db.JournalLedgerEntries
            .Where(x => x.Side == JournalEntrySide.Credit)
            .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;

        return Ok(new DashboardReportResponse(
            branchCount,
            customerCount,
            activeMemberCount,
            depositAccountCount,
            loanApplicationCount,
            employeeCount,
            pendingPayrollCount,
            FormatAmount(debits),
            FormatAmount(credits),
            debits == credits));
    }

    [HttpGet("exports/trial-balance.csv")]
    [Authorize(Policy = PermissionCodes.ReportExport)]
    public async Task<IActionResult> ExportTrialBalance(
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue)
            return BadRequest("X-Organization-Id is required.");
        if (fromDate.HasValue && toDate.HasValue && fromDate > toDate)
            return BadRequest("The start date must be on or before the end date.");

        var query =
            from entry in db.JournalLedgerEntries.AsNoTracking()
            join posting in db.JournalPostings.AsNoTracking()
                on new { entry.JournalPostingId, entry.OrganizationId }
                equals new { JournalPostingId = posting.Id, posting.OrganizationId }
            join account in db.ChartOfAccounts.AsNoTracking()
                on new { entry.ChartOfAccountId, entry.OrganizationId }
                equals new { ChartOfAccountId = account.Id, account.OrganizationId }
            select new { entry, posting, account };

        if (fromDate.HasValue)
            query = query.Where(x => x.posting.PostingDate >= fromDate.Value);
        if (toDate.HasValue)
            query = query.Where(x => x.posting.PostingDate <= toDate.Value);

        var rows = await query
            .GroupBy(x => new { x.account.Code, x.account.Name })
            .Select(group => new
            {
                group.Key.Code,
                group.Key.Name,
                Debits = group
                    .Where(x => x.entry.Side == JournalEntrySide.Debit)
                    .Sum(x => (decimal?)x.entry.Amount) ?? 0m,
                Credits = group
                    .Where(x => x.entry.Side == JournalEntrySide.Credit)
                    .Sum(x => (decimal?)x.entry.Amount) ?? 0m
            })
            .OrderBy(x => x.Code)
            .ToListAsync(cancellationToken);

        var csv = new StringBuilder();
        csv.AppendLine("Account Code,Account Name,Debit,Credit");
        foreach (var row in rows)
        {
            csv.AppendLine(string.Join(',',
                Escape(row.Code),
                Escape(row.Name),
                FormatAmount(row.Debits),
                FormatAmount(row.Credits)));
        }

        return File(
            Encoding.UTF8.GetBytes(csv.ToString()),
            "text/csv",
            $"trial-balance-{DateOnly.FromDateTime(DateTime.UtcNow):yyyy-MM-dd}.csv");
    }

    private static string FormatAmount(decimal amount) =>
        amount.ToString("0.0####", CultureInfo.InvariantCulture);

    private static string Escape(string value)
    {
        var escaped = value.Replace("\"", "\"\"");
        return escaped.IndexOfAny([',', '"', '\r', '\n']) >= 0
            ? $"\"{escaped}\""
            : escaped;
    }
}
