using System.Globalization;
using System.Text;
using Credora.Api.Authorization;
using Credora.Api.Branches;
using Credora.Api.Contracts;
using Credora.Application.Abstractions;
using Credora.Domain.Accounting;
using Credora.Domain.Deposits;
using Credora.Domain.HR;
using Credora.Domain.Loans;
using Credora.Domain.Memberships;
using Credora.Domain.Organizations;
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
    public async Task<ActionResult<DashboardReportResponse>> Dashboard(
        CancellationToken cancellationToken,
        [FromQuery] Guid? branchId = null,
        [FromQuery] bool includeAllBranches = false)
    {
        if (!organization.OrganizationId.HasValue)
            return BadRequest("X-Organization-Id is required.");
        if (!CanReadBranches() || includeAllBranches && !CanManageBranches())
            return Forbid();
        var effectiveBranchId = branchId ??
            (includeAllBranches && CanManageBranches() ? null : organization.AssignedBranchId);
        if (branchId.HasValue &&
            !OrganizationBranchAssignment.CanSelect(branchId, organization.AssignedBranchId, User))
            return Forbid();
        if (effectiveBranchId.HasValue &&
            !await db.Branches.AnyAsync(x => x.Id == effectiveBranchId.Value, cancellationToken))
        {
            return NotFound("Branch was not found in the active organization.");
        }

        var branchCount = effectiveBranchId.HasValue
            ? 1
            : await db.Branches.CountAsync(cancellationToken);
        var customerQuery = db.Customers.AsQueryable();
        var memberQuery = db.Members.AsQueryable();
        var depositAccountQuery = db.DepositAccounts.AsQueryable();
        var loanApplicationQuery = db.LoanApplications.AsQueryable();
        var employeeQuery = db.Employees.AsQueryable();
        var payrollQuery = db.PayrollRuns.AsQueryable();
        var ledgerQuery = db.JournalLedgerEntries.AsQueryable();
        if (effectiveBranchId.HasValue)
        {
            customerQuery = customerQuery.Where(x => x.BranchId == effectiveBranchId);
            memberQuery = memberQuery.Where(x =>
                db.Customers.Any(customer =>
                    customer.Id == x.CustomerId &&
                    customer.BranchId == effectiveBranchId));
            depositAccountQuery = depositAccountQuery.Where(x => x.BranchId == effectiveBranchId);
            loanApplicationQuery = loanApplicationQuery.Where(x => x.BranchId == effectiveBranchId);
            employeeQuery = employeeQuery.Where(x => x.BranchId == effectiveBranchId);
            payrollQuery = payrollQuery.Where(x => x.BranchId == effectiveBranchId);
            ledgerQuery = ledgerQuery.Where(x => x.BranchId == effectiveBranchId);
        }

        var customerCount = await customerQuery.CountAsync(cancellationToken);
        var activeMemberCount = await memberQuery.CountAsync(
            x => x.Status == MemberStatus.Active,
            cancellationToken);
        var depositAccountCount = await depositAccountQuery.CountAsync(cancellationToken);
        var loanApplicationCount = await loanApplicationQuery.CountAsync(cancellationToken);
        var employeeCount = await employeeQuery.CountAsync(
            x => x.Status == EmployeeStatus.Active,
            cancellationToken);
        var pendingPayrollCount = await payrollQuery.CountAsync(
            x => x.Status == PayrollRunStatus.Draft || x.Status == PayrollRunStatus.Submitted,
            cancellationToken);

        var debits = await ledgerQuery
            .Where(x => x.Side == JournalEntrySide.Debit)
            .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;
        var credits = await ledgerQuery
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

    [HttpGet("branches")]
    [Authorize(Policy = PermissionCodes.ReportAccess)]
    public async Task<ActionResult<IReadOnlyList<BranchReportOption>>> GetBranches(
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue)
            return BadRequest("X-Organization-Id is required.");
        if (!CanReadBranches())
            return Forbid();
        if (!CanManageBranches() && !organization.AssignedBranchId.HasValue)
            return Ok(Array.Empty<BranchReportOption>());

        var branchQuery = db.Branches.AsNoTracking().Where(x => x.IsActive);
        if (!CanManageBranches())
            branchQuery = branchQuery.Where(x => x.Id == organization.AssignedBranchId);
        var branches = await branchQuery
            .OrderBy(x => x.Name)
            .Select(x => new BranchReportOption(x.Id, x.Code, x.Name))
            .ToListAsync(cancellationToken);
        return Ok(branches);
    }

    [HttpGet("branches/{branchId:guid}")]
    [Authorize(Policy = PermissionCodes.ReportAccess)]
    public async Task<ActionResult<BranchReportResponse>> Branch(
        Guid branchId,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue)
            return BadRequest("X-Organization-Id is required.");
        if (!CanReadBranches())
            return Forbid();
        if (!OrganizationBranchAssignment.CanSelect(branchId, organization.AssignedBranchId, User))
            return Forbid();

        var branch = await db.Branches.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == branchId, cancellationToken);
        if (branch is null) return NotFound("Branch was not found in the active organization.");

        return Ok(await BuildBranchReportAsync(branch, cancellationToken));
    }

    [HttpGet("branches/summary")]
    [Authorize(Policy = PermissionCodes.ReportAccess)]
    public async Task<ActionResult<BranchReportResponse>> AllBranches(
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue)
            return BadRequest("X-Organization-Id is required.");
        if (!CanReadBranches() || !CanManageBranches() && !organization.AssignedBranchId.HasValue)
            return Forbid();
        if (!CanManageBranches() && organization.AssignedBranchId is Guid assignedBranchId)
        {
            var assignedBranch = await db.Branches.AsNoTracking()
                .SingleOrDefaultAsync(x => x.Id == assignedBranchId, cancellationToken);
            if (assignedBranch is null)
                return NotFound("The assigned branch was not found in the active organization.");
            return Ok(await BuildBranchReportAsync(assignedBranch, cancellationToken));
        }

        return Ok(await BuildBranchReportAsync(null, cancellationToken));
    }

    private async Task<BranchReportResponse> BuildBranchReportAsync(
        Branch? branch,
        CancellationToken cancellationToken)
    {
        var businessDayQuery = db.BranchBusinessDays.AsNoTracking();
        if (branch is not null)
            businessDayQuery = businessDayQuery.Where(x => x.BranchId == branch.Id);
        var businessDays = await businessDayQuery
            .Select(x => new { x.Id, x.IsClosed })
            .ToListAsync(cancellationToken);
        var businessDayIds = businessDays.Select(x => x.Id).ToArray();
        var sessions = await db.TellerSessions.AsNoTracking()
            .Where(x => businessDayIds.Contains(x.BranchBusinessDayId))
            .Select(x => new { x.Id, x.IsClosed })
            .ToListAsync(cancellationToken);
        var sessionIds = sessions.Select(x => x.Id).ToArray();

        var cashTransactions = await db.DepositCashTransactions.AsNoTracking()
            .Where(x => sessionIds.Contains(x.TellerSessionId))
            .Select(x => new
            {
                x.Status,
                x.Type,
                x.Amount
            })
            .ToListAsync(cancellationToken);
        var cashTransfers = await db.TellerCashTransfers.AsNoTracking()
            .Where(x =>
                sessionIds.Contains(x.FromTellerSessionId) ||
                sessionIds.Contains(x.ToTellerSessionId))
            .Select(x => new { x.Status, x.Amount })
            .ToListAsync(cancellationToken);

        var postedDeposits = cashTransactions
            .Where(x =>
                x.Status == DepositCashTransactionStatus.Posted &&
                x.Type == DepositCashTransactionType.Deposit)
            .Sum(x => x.Amount);
        var postedWithdrawals = cashTransactions
            .Where(x =>
                x.Status == DepositCashTransactionStatus.Posted &&
                x.Type == DepositCashTransactionType.Withdrawal)
            .Sum(x => x.Amount);
        var acceptedTransfers = cashTransfers
            .Where(x => x.Status == TellerCashTransferStatus.Accepted)
            .Sum(x => x.Amount);

        return new BranchReportResponse(
            branch?.Id,
            branch?.Code,
            branch?.Name ?? "All branches",
            businessDays.Count,
            businessDays.Count(x => !x.IsClosed),
            sessions.Count,
            sessions.Count(x => !x.IsClosed),
            cashTransactions.Count,
            cashTransactions.Count(x => x.Status == DepositCashTransactionStatus.PendingApproval),
            cashTransactions.Count(x => x.Status == DepositCashTransactionStatus.Posted),
            cashTransactions.Count(x => x.Status == DepositCashTransactionStatus.Rejected),
            FormatAmount(postedDeposits),
            FormatAmount(postedWithdrawals),
            cashTransfers.Count,
            cashTransfers.Count(x => x.Status == TellerCashTransferStatus.Pending),
            cashTransfers.Count(x => x.Status == TellerCashTransferStatus.Accepted),
            cashTransfers.Count(x => x.Status == TellerCashTransferStatus.Cancelled),
            FormatAmount(acceptedTransfers));
    }

    [HttpGet("exports/trial-balance.csv")]
    [Authorize(Policy = PermissionCodes.ReportExport)]
    public async Task<IActionResult> ExportTrialBalance(
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        [FromQuery] Guid? branchId,
        [FromQuery] bool includeAllBranches,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue)
            return BadRequest("X-Organization-Id is required.");
        if (!CanReadBranches() || includeAllBranches && !CanManageBranches())
            return Forbid();
        if (fromDate.HasValue && toDate.HasValue && fromDate > toDate)
            return BadRequest("The start date must be on or before the end date.");
        if (branchId.HasValue &&
            !OrganizationBranchAssignment.CanSelect(branchId, organization.AssignedBranchId, User))
            return Forbid();
        var effectiveBranchId = branchId ??
            (includeAllBranches && CanManageBranches() ? null : organization.AssignedBranchId);
        if (effectiveBranchId.HasValue &&
            !await db.Branches.AnyAsync(x => x.Id == effectiveBranchId.Value, cancellationToken))
        {
            return NotFound("Branch was not found in the active organization.");
        }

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
        if (effectiveBranchId.HasValue)
            query = query.Where(x => x.entry.BranchId == effectiveBranchId);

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

    private bool CanManageBranches() =>
        User.FindAll("permission").Any(claim =>
            claim.Value == PermissionCodes.BranchManage);

    private bool CanReadBranches() =>
        User.FindAll("permission").Any(claim =>
            claim.Value is PermissionCodes.BranchRead or PermissionCodes.BranchManage);

    private static string Escape(string value)
    {
        var escaped = value.Replace("\"", "\"\"");
        return escaped.IndexOfAny([',', '"', '\r', '\n']) >= 0
            ? $"\"{escaped}\""
            : escaped;
    }
}
