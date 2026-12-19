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

    [HttpGet("loans")]
    [Authorize(Policy = PermissionCodes.ReportAccess)]
    public async Task<ActionResult<LoanPortfolioReportResponse>> LoanPortfolio(
        CancellationToken cancellationToken,
        [FromQuery] Guid? branchId = null,
        [FromQuery] bool includeAllBranches = false,
        [FromQuery] DateOnly? asOfDate = null)
    {
        if (!organization.OrganizationId.HasValue)
            return BadRequest("X-Organization-Id is required.");
        if (!CanReadBranches() || includeAllBranches && !CanManageBranches())
            return Forbid();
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
        var reportDate = asOfDate ?? DateOnly.FromDateTime(DateTime.UtcNow);

        var accountQuery = db.LoanAccounts.AsNoTracking()
            .Include(x => x.SubledgerEntries)
            .Include(x => x.LoanApplication)
                .ThenInclude(application => application.RepaymentSchedule)
                    .ThenInclude(schedule => schedule!.Installments)
                        .ThenInclude(installment => installment.RepaymentEntries)
                            .ThenInclude(entry => entry.ReceiptConfirmation)
            .Where(x => DateOnly.FromDateTime(x.OpenedAt.UtcDateTime) <= reportDate);
        if (effectiveBranchId.HasValue)
            accountQuery = accountQuery.Where(x => x.BranchId == effectiveBranchId);

        var accounts = await accountQuery.ToListAsync(cancellationToken);
        var activeAccounts = accounts.Where(x => x.Status == LoanAccountStatus.Active).ToList();
        var closedAccounts = accounts.Where(x => x.Status == LoanAccountStatus.Closed).ToList();

        var disbursedPrincipal = accounts.Sum(x => x.DisbursedPrincipal);
        var principalOutstanding = activeAccounts.Sum(x => x.PrincipalOutstanding);
        var accruedInterest = activeAccounts.Sum(x => x.AccruedInterest);
        var outstandingCharges = activeAccounts.Sum(x => x.OutstandingCharges);
        var totalOutstanding = principalOutstanding + accruedInterest + outstandingCharges;

        var confirmedCollections = accounts
            .SelectMany(x => x.SubledgerEntries)
            .Where(x =>
                x.Type == LoanAccountSubledgerEntryType.PrincipalRepayment &&
                x.TransactionDate <= reportDate)
            .Sum(x => x.Amount);

        decimal overduePrincipal = 0m;
        decimal overdueInterest = 0m;
        decimal overdueCharges = 0m;
        var overdueAccountCount = 0;
        var bucketAmounts = new decimal[4];
        var bucketAccountIds = new HashSet<Guid>[4]
        {
            [], [], [], []
        };

        foreach (var account in activeAccounts)
        {
            var schedule = account.LoanApplication.RepaymentSchedule;
            if (schedule is null) continue;
            var accountOverdue = false;
            foreach (var installment in schedule.Installments)
            {
                var overdueDate = installment.DueDate.AddDays(schedule.GracePeriodDays);
                if (overdueDate >= reportDate) continue;

                var confirmedAmount = installment.RepaymentEntries
                    .Where(x =>
                        x.ReceiptConfirmation is not null &&
                        x.PaymentDate <= reportDate)
                    .Sum(x => x.Amount);
                var remainingScheduled = decimal.Max(
                    0m,
                    installment.ScheduledAmount - confirmedAmount);
                if (remainingScheduled <= 0) continue;

                var interestRemaining = decimal.Max(
                    0m,
                    installment.InterestAmount -
                    decimal.Min(confirmedAmount, installment.InterestAmount));
                var principalRemaining = decimal.Max(
                    0m,
                    installment.PrincipalAmount -
                    decimal.Max(0m, confirmedAmount - installment.InterestAmount));
                var chargeRemaining = installment.LateFeeAmount;

                overduePrincipal += principalRemaining;
                overdueInterest += interestRemaining;
                overdueCharges += chargeRemaining;
                accountOverdue = true;

                var daysPastGrace = reportDate.DayNumber - overdueDate.DayNumber;
                var bucket = daysPastGrace switch
                {
                    <= 30 => 0,
                    <= 60 => 1,
                    <= 90 => 2,
                    _ => 3
                };
                bucketAmounts[bucket] += principalRemaining + interestRemaining + chargeRemaining;
                bucketAccountIds[bucket].Add(account.Id);
            }
            if (accountOverdue) overdueAccountCount++;
        }

        var receivableIds = accounts
            .Where(x => x.LoanReceivableAccountId.HasValue)
            .Select(x => x.LoanReceivableAccountId!.Value)
            .Distinct()
            .ToArray();
        var ledgerReceivableBalance = await db.JournalLedgerEntries.AsNoTracking()
            .Join(
                db.JournalPostings.AsNoTracking(),
                entry => new { entry.JournalPostingId, entry.OrganizationId },
                posting => new { JournalPostingId = posting.Id, posting.OrganizationId },
                (entry, posting) => new { entry, posting })
            .Where(x =>
                receivableIds.Contains(x.entry.ChartOfAccountId) &&
                x.posting.PostingDate <= reportDate &&
                (!effectiveBranchId.HasValue ||
                 x.entry.BranchId == effectiveBranchId))
            .SumAsync(x =>
                (decimal?)(
                    x.entry.Side == JournalEntrySide.Debit
                        ? x.entry.Amount
                        : -x.entry.Amount),
                cancellationToken) ?? 0m;

        var branchName = "All branches";
        string? branchCode = null;
        if (effectiveBranchId.HasValue)
        {
            var branch = await db.Branches.AsNoTracking()
                .SingleAsync(x => x.Id == effectiveBranchId.Value, cancellationToken);
            branchCode = branch.Code;
            branchName = branch.Name;
        }

        var buckets = new[]
        {
            new LoanArrearsBucketResponse("1-30 days", bucketAccountIds[0].Count, FormatAmount(bucketAmounts[0])),
            new LoanArrearsBucketResponse("31-60 days", bucketAccountIds[1].Count, FormatAmount(bucketAmounts[1])),
            new LoanArrearsBucketResponse("61-90 days", bucketAccountIds[2].Count, FormatAmount(bucketAmounts[2])),
            new LoanArrearsBucketResponse("Over 90 days", bucketAccountIds[3].Count, FormatAmount(bucketAmounts[3]))
        };

        return Ok(new LoanPortfolioReportResponse(
            effectiveBranchId,
            branchCode,
            branchName,
            reportDate,
            activeAccounts.Count,
            closedAccounts.Count,
            overdueAccountCount,
            FormatAmount(disbursedPrincipal),
            FormatAmount(principalOutstanding),
            FormatAmount(accruedInterest),
            FormatAmount(outstandingCharges),
            FormatAmount(totalOutstanding),
            FormatAmount(confirmedCollections),
            FormatAmount(overduePrincipal),
            FormatAmount(overdueInterest),
            FormatAmount(overdueCharges),
            FormatAmount(ledgerReceivableBalance),
            decimal.Round(ledgerReceivableBalance, 4) == decimal.Round(totalOutstanding, 4),
            buckets));
    }

    [HttpGet("loans/arrears-trend")]
    [Authorize(Policy = PermissionCodes.ReportAccess)]
    public async Task<ActionResult<LoanArrearsTrendResponse>> LoanArrearsTrend(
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

        var endDate = toDate ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var startDate = fromDate ?? endDate.AddDays(-30);
        if (startDate > endDate)
            return BadRequest("The start date must be on or before the end date.");

        var snapshots = db.LoanArrearsSnapshots.AsNoTracking()
            .Where(x => x.SnapshotDate >= startDate && x.SnapshotDate <= endDate);
        if (effectiveBranchId.HasValue)
        {
            snapshots = snapshots.Where(x =>
                db.LoanAccounts.Any(account =>
                    account.Id == x.LoanAccountId &&
                    account.BranchId == effectiveBranchId));
        }

        var rows = await snapshots
            .OrderBy(x => x.SnapshotDate)
            .Select(x => new
            {
                x.SnapshotDate,
                x.LoanAccountId,
                x.PrincipalOverdue,
                x.InterestOverdue,
                x.ChargesOverdue,
                x.ArrearsBucket
            })
            .ToListAsync(cancellationToken);

        var points = rows
            .GroupBy(x => x.SnapshotDate)
            .Select(group =>
            {
                var buckets = group
                    .GroupBy(x => x.ArrearsBucket)
                    .Select(bucket =>
                    {
                        var amount = bucket.Sum(x =>
                            x.PrincipalOverdue + x.InterestOverdue + x.ChargesOverdue);
                        return new LoanArrearsTrendBucketResponse(
                            NormalizeBucketLabel(bucket.Key),
                            bucket.Select(x => x.LoanAccountId).Distinct().Count(),
                            FormatAmount(amount));
                    })
                    .OrderBy(x => x.Label)
                    .ToList();
                var principal = group.Sum(x => x.PrincipalOverdue);
                var interest = group.Sum(x => x.InterestOverdue);
                var charges = group.Sum(x => x.ChargesOverdue);
                return new LoanArrearsTrendPointResponse(
                    group.Key,
                    group.Select(x => x.LoanAccountId).Distinct().Count(),
                    FormatAmount(principal),
                    FormatAmount(interest),
                    FormatAmount(charges),
                    FormatAmount(principal + interest + charges),
                    buckets);
            })
            .ToList();

        var branchName = "All branches";
        string? branchCode = null;
        if (effectiveBranchId.HasValue)
        {
            var branch = await db.Branches.AsNoTracking()
                .SingleAsync(x => x.Id == effectiveBranchId.Value, cancellationToken);
            branchCode = branch.Code;
            branchName = branch.Name;
        }

        return Ok(new LoanArrearsTrendResponse(
            effectiveBranchId,
            branchCode,
            branchName,
            startDate,
            endDate,
            points));
    }

    [HttpGet("exports/loan-arrears-trend.csv")]
    [Authorize(Policy = PermissionCodes.ReportExport)]
    public async Task<IActionResult> ExportLoanArrearsTrend(
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        [FromQuery] Guid? branchId,
        [FromQuery] bool includeAllBranches,
        CancellationToken cancellationToken)
    {
        var result = await LoanArrearsTrend(
            fromDate,
            toDate,
            branchId,
            includeAllBranches,
            cancellationToken);
        if (result.Result is not OkObjectResult ok ||
            ok.Value is not LoanArrearsTrendResponse trend)
        {
            return result.Result ?? NotFound();
        }

        var csv = new StringBuilder();
        csv.AppendLine("Snapshot Date,Branch,Accounts,Principal Overdue,Interest Overdue,Charges Overdue,Total Overdue");
        foreach (var point in trend.Points)
        {
            csv.AppendLine(string.Join(',',
                point.SnapshotDate.ToString("yyyy-MM-dd"),
                Escape(trend.BranchName),
                point.AccountCount,
                point.PrincipalOverdue,
                point.InterestOverdue,
                point.ChargesOverdue,
                point.TotalOverdue));
        }

        return File(
            Encoding.UTF8.GetBytes(csv.ToString()),
            "text/csv",
            $"loan-arrears-trend-{trend.FromDate:yyyy-MM-dd}-to-{trend.ToDate:yyyy-MM-dd}.csv");
    }

    [HttpGet("exports/loan-portfolio.csv")]
    [Authorize(Policy = PermissionCodes.ReportExport)]
    public async Task<IActionResult> ExportLoanPortfolio(
        [FromQuery] Guid? branchId,
        [FromQuery] bool includeAllBranches,
        [FromQuery] DateOnly? asOfDate,
        CancellationToken cancellationToken)
    {
        var result = await LoanPortfolio(cancellationToken, branchId, includeAllBranches, asOfDate);
        if (result.Result is not OkObjectResult ok ||
            ok.Value is not LoanPortfolioReportResponse report)
        {
            return result.Result ?? NotFound();
        }

        var csv = new StringBuilder();
        csv.AppendLine("Metric,Value");
        csv.AppendLine(string.Join(',', Escape("As of date"), Escape(report.AsOfDate.ToString("yyyy-MM-dd"))));
        csv.AppendLine(string.Join(',', Escape("Branch"), Escape(report.BranchName)));
        csv.AppendLine(string.Join(',', Escape("Active account count"), report.ActiveAccountCount));
        csv.AppendLine(string.Join(',', Escape("Closed account count"), report.ClosedAccountCount));
        csv.AppendLine(string.Join(',', Escape("Overdue account count"), report.OverdueAccountCount));
        csv.AppendLine(string.Join(',', Escape("Disbursed principal"), report.DisbursedPrincipal));
        csv.AppendLine(string.Join(',', Escape("Principal outstanding"), report.PrincipalOutstanding));
        csv.AppendLine(string.Join(',', Escape("Accrued interest"), report.AccruedInterest));
        csv.AppendLine(string.Join(',', Escape("Outstanding charges"), report.OutstandingCharges));
        csv.AppendLine(string.Join(',', Escape("Total outstanding"), report.TotalOutstanding));
        csv.AppendLine(string.Join(',', Escape("Confirmed collections"), report.ConfirmedCollections));
        csv.AppendLine(string.Join(',', Escape("Overdue principal"), report.OverduePrincipal));
        csv.AppendLine(string.Join(',', Escape("Overdue interest"), report.OverdueInterest));
        csv.AppendLine(string.Join(',', Escape("Overdue charges"), report.OverdueCharges));
        csv.AppendLine(string.Join(',', Escape("Ledger receivable balance"), report.LedgerReceivableBalance));
        csv.AppendLine(string.Join(',', Escape("Ledger reconciled"), report.LedgerReconciled));
        csv.AppendLine();
        csv.AppendLine("Arrears bucket,Account count,Amount");
        foreach (var bucket in report.ArrearsBuckets)
        {
            csv.AppendLine(string.Join(',',
                Escape(bucket.Label),
                bucket.AccountCount,
                bucket.Amount));
        }

        return File(
            Encoding.UTF8.GetBytes(csv.ToString()),
            "text/csv",
            $"loan-portfolio-{report.AsOfDate:yyyy-MM-dd}.csv");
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

    private static string NormalizeBucketLabel(string bucket) =>
        bucket switch
        {
            "1-30" => "1-30 days",
            "31-60" => "31-60 days",
            "61-90" => "61-90 days",
            "Over-90" => "Over 90 days",
            "Current" => "Current",
            _ => bucket
        };
}
