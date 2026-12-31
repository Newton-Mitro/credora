using System.Data;
using System.Globalization;
using Credora.Api;
using Credora.Api.Authorization;
using Credora.Api.Branches;
using Credora.Api.Contracts;
using Credora.Application.Abstractions;
using Credora.Domain.Organizations;
using Credora.Domain.Deposits;
using Credora.Domain.Loans;
using Credora.Domain.Shares;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace Credora.Api.Controllers;

[ApiController]
[Route("api/v1/branches/business-days")]
public sealed class BranchBusinessDaysController(
    CredoraDbContext db,
    IOrganizationContext organization,
    ICurrentActorContext actor) : ControllerBase
{
    [HttpGet("paged")]
    [Authorize(Policy = PermissionCodes.BranchBusinessDaysAccess)]
    public async Task<ActionResult<PagedResponse<BranchBusinessDayResponse>>> GetPaged(
        [FromQuery] PaginationQuery pagination,
        [FromQuery] Guid? branchId,
        CancellationToken cancellationToken,
        [FromQuery] bool includeAllBranches = false)
    {
        if (!organization.OrganizationId.HasValue)
        {
            return BadRequest("X-Organization-Id is required.");
        }
        if (!pagination.IsValid)
        {
            return BadRequest(PaginationQuery.InvalidMessage);
        }
        if (!OrganizationBranchAssignment.TryResolveFilter(
                branchId, includeAllBranches, actor.AssignedBranchId, User, out var effectiveBranchId))
        {
            return Forbid();
        }

        var query =
            from businessDay in db.BranchBusinessDays.AsNoTracking()
            join branch in db.Branches.AsNoTracking()
                on new { businessDay.BranchId, businessDay.OrganizationId }
                equals new { BranchId = branch.Id, branch.OrganizationId }
            select new { BusinessDay = businessDay, Branch = branch };
        if (effectiveBranchId.HasValue)
        {
            query = query.Where(x => x.BusinessDay.BranchId == effectiveBranchId.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var pageDays = await query
            .OrderByDescending(x => x.BusinessDay.BusinessDate)
            .ThenBy(x => x.Branch.Code)
            .ThenBy(x => x.BusinessDay.Id)
            .Skip((int)pagination.Offset)
            .Take(pagination.PageSize)
            .ToListAsync(cancellationToken);
        var businessDayIds = pageDays.Select(x => x.BusinessDay.Id).ToArray();
        var sessions = await db.TellerSessions.AsNoTracking()
            .Where(x => businessDayIds.Contains(x.BranchBusinessDayId))
            .ToListAsync(cancellationToken);
        var sessionIds = sessions.Select(x => x.Id).ToArray();
        var incoming = await db.TellerCashTransfers.AsNoTracking()
            .Where(x => sessionIds.Contains(x.ToTellerSessionId) &&
                        x.Status == TellerCashTransferStatus.Accepted)
            .GroupBy(x => x.ToTellerSessionId)
            .Select(x => new { SessionId = x.Key, Amount = x.Sum(transfer => transfer.Amount) })
            .ToDictionaryAsync(x => x.SessionId, x => x.Amount, cancellationToken);
        var outgoing = await db.TellerCashTransfers.AsNoTracking()
            .Where(x => sessionIds.Contains(x.FromTellerSessionId) &&
                        x.Status == TellerCashTransferStatus.Accepted)
            .GroupBy(x => x.FromTellerSessionId)
            .Select(x => new { SessionId = x.Key, Amount = x.Sum(transfer => transfer.Amount) })
            .ToDictionaryAsync(x => x.SessionId, x => x.Amount, cancellationToken);
        var transactionAmounts = await db.DepositCashTransactions.AsNoTracking()
            .Where(x => sessionIds.Contains(x.TellerSessionId) &&
                        x.Status == DepositCashTransactionStatus.Posted)
            .GroupBy(x => x.TellerSessionId)
            .Select(x => new
            {
                SessionId = x.Key,
                Amount = x.Sum(cashTransaction =>
                    cashTransaction.Type == DepositCashTransactionType.Deposit
                        ? cashTransaction.Amount
                        : -cashTransaction.Amount)
            })
            .ToDictionaryAsync(x => x.SessionId, x => x.Amount, cancellationToken);
        var loanDisbursementAmounts = await db.LoanApplicationDisbursementRequests.AsNoTracking()
            .Where(x => sessionIds.Contains(x.TellerSessionId ?? Guid.Empty) &&
                        x.Channel == LoanDisbursementChannel.TellerCash &&
                        x.Status == LoanDisbursementRequestStatus.Posted)
            .GroupBy(x => x.TellerSessionId!.Value)
            .Select(x => new { SessionId = x.Key, Amount = x.Sum(disbursement => disbursement.Amount) })
            .ToDictionaryAsync(x => x.SessionId, x => x.Amount, cancellationToken);
        var sharePurchaseAmounts = await db.SharePurchaseTransactions.AsNoTracking()
            .Where(x => sessionIds.Contains(x.TellerSessionId) &&
                        x.Status == SharePurchaseStatus.Posted)
            .GroupBy(x => x.TellerSessionId)
            .Select(x => new { SessionId = x.Key, Amount = x.Sum(purchase => purchase.Amount) })
            .ToDictionaryAsync(x => x.SessionId, x => x.Amount, cancellationToken);
        var closedByDisplayNames = await UserDisplayNameResolver.LoadAsync(
            db,
            pageDays.Select(x => x.BusinessDay.ClosedById),
            cancellationToken);

        var rows = pageDays.Select(x =>
        {
            var daySessions = sessions.Where(session =>
                session.BranchBusinessDayId == x.BusinessDay.Id).ToArray();
            var expectedTotal = daySessions.Sum(session =>
                session.OpeningCash +
                incoming.GetValueOrDefault(session.Id) -
                outgoing.GetValueOrDefault(session.Id) +
                transactionAmounts.GetValueOrDefault(session.Id) -
                loanDisbursementAmounts.GetValueOrDefault(session.Id) +
                sharePurchaseAmounts.GetValueOrDefault(session.Id));
            var countedTotal = daySessions.Sum(session => session.ClosingCash ?? 0m);
            var varianceTotal = daySessions.Sum(session => session.CashVariance ?? 0m);
            return ToResponse(
                x.BusinessDay,
                x.Branch,
                x.BusinessDay.ExpectedCashTotal ?? expectedTotal,
                x.BusinessDay.CountedCashTotal ?? countedTotal,
                x.BusinessDay.CashVarianceTotal ?? varianceTotal,
                daySessions.Length,
                daySessions.Count(session => !session.IsClosed),
                x.BusinessDay.CashVarianceCount ??
                    daySessions.Count(session => session.CashVariance.GetValueOrDefault() != 0),
                x.BusinessDay.ClosedById is { } closedById
                    ? closedByDisplayNames.GetValueOrDefault(closedById)
                    : null);
        }).ToList();

        return Ok(new PagedResponse<BranchBusinessDayResponse>(
            rows,
            pagination.Page,
            pagination.PageSize,
            totalCount));
    }

    [HttpPost]
    [Authorize(Policy = PermissionCodes.BranchBusinessDaysOpen)]
    public async Task<ActionResult<BranchBusinessDayResponse>> Open(
        OpenBranchBusinessDayRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue)
        {
            return BadRequest("X-Organization-Id is required.");
        }
        if (!actor.UserId.HasValue)
        {
            return Unauthorized();
        }
        if (!OrganizationBranchAssignment.CanSelect(request.BranchId, actor.AssignedBranchId, User))
        {
            return Forbid();
        }
        var branchId = OrganizationBranchAssignment.ForCreate(request.BranchId, actor.AssignedBranchId);
        if (!branchId.HasValue || branchId == Guid.Empty || request.BusinessDate == default)
        {
            return BadRequest("Assign this staff member to a branch and provide a business date.");
        }

        var branch = await db.Branches
            .SingleOrDefaultAsync(x => x.Id == branchId.Value && x.IsActive, cancellationToken);
        if (branch is null)
        {
            return NotFound("The active branch was not found in this organization.");
        }

        await using var transaction = await BeginSerializableTransactionAsync(cancellationToken);
        try
        {
            if (await db.BranchBusinessDays.AnyAsync(
                    x => x.BranchId == branchId.Value && !x.IsClosed,
                    cancellationToken))
            {
                return Conflict("Close the current branch business day before opening another.");
            }

            var latestDate = await db.BranchBusinessDays
                .Where(x => x.BranchId == branchId.Value)
                .Select(x => (DateOnly?)x.BusinessDate)
                .MaxAsync(cancellationToken);
            if (latestDate.HasValue && request.BusinessDate <= latestDate.Value)
            {
                return Conflict("A new business day must be later than the branch's most recent business day.");
            }

            var businessDay = new BranchBusinessDay
            {
                OrganizationId = organization.OrganizationId.Value,
                BranchId = branch.Id,
                BusinessDate = request.BusinessDate,
                OpenedAt = DateTimeOffset.UtcNow,
                OpenedById = actor.UserId.Value
            };
            db.BranchBusinessDays.Add(businessDay);
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }

            return Ok(ToResponse(businessDay, branch));
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "IX_branch_business_days_OrganizationId_BranchId"
            } or PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "IX_branch_business_days_OrganizationId_BranchId_BusinessDate"
            })
        {
            return Conflict("The branch already has an open business day or this business date was already recorded.");
        }
        catch (Exception exception) when (IsSerializationFailure(exception))
        {
            return Conflict("The branch business day changed concurrently. Refresh and try again.");
        }
    }

    [HttpPost("{id:guid}/close")]
    [Authorize(Policy = PermissionCodes.BranchBusinessDaysClose)]
    public async Task<IActionResult> Close(
        Guid id,
        CloseBranchBusinessDayRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue)
        {
            return BadRequest("X-Organization-Id is required.");
        }
        if (!actor.UserId.HasValue)
        {
            return Unauthorized();
        }
        if (request.CashVarianceAcknowledgementReason?.Trim().Length > 500)
        {
            return BadRequest("The cash variance acknowledgement must be at most 500 characters.");
        }

        await using var transaction = await BeginSerializableTransactionAsync(cancellationToken);
        try
        {
            var businessDay = await db.BranchBusinessDays
                .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (businessDay is null)
            {
                return NotFound();
            }
            if (businessDay.IsClosed)
            {
                return Conflict("This branch business day is already closed.");
            }
            if (await db.TellerSessions.AnyAsync(
                    x => x.BranchBusinessDayId == businessDay.Id && !x.IsClosed,
                    cancellationToken))
            {
                return Conflict("Close all teller sessions before closing the branch business day.");
            }

            var sessions = await db.TellerSessions
                .Where(x => x.BranchBusinessDayId == businessDay.Id)
                .ToListAsync(cancellationToken);
            var sessionIds = sessions.Select(x => x.Id).ToArray();
            if (await db.TellerCashTransfers.AnyAsync(
                    x => (sessionIds.Contains(x.FromTellerSessionId) ||
                          sessionIds.Contains(x.ToTellerSessionId)) &&
                         x.Status == TellerCashTransferStatus.Pending,
                    cancellationToken))
            {
                return Conflict("Resolve pending teller cash transfers before closing the branch business day.");
            }
            if (await db.DepositCashTransactions.AnyAsync(
                    x => sessionIds.Contains(x.TellerSessionId) &&
                         x.Status == DepositCashTransactionStatus.PendingApproval,
                    cancellationToken))
            {
                return Conflict("Resolve pending deposit cash transactions before closing the branch business day.");
            }
            if (await db.SharePurchaseTransactions.AnyAsync(
                    x => sessionIds.Contains(x.TellerSessionId) &&
                         x.Status == SharePurchaseStatus.PendingApproval,
                    cancellationToken))
            {
                return Conflict("Resolve pending share purchases before closing the branch business day.");
            }
            if (await db.LoanApplicationDisbursementRequests.AnyAsync(
                    x => sessionIds.Contains(x.TellerSessionId ?? Guid.Empty) &&
                         x.Status == LoanDisbursementRequestStatus.Pending,
                    cancellationToken))
            {
                return Conflict("Resolve pending loan disbursement requests before closing the branch business day.");
            }

            var acceptedIncoming = await db.TellerCashTransfers
                .Where(x => sessionIds.Contains(x.ToTellerSessionId) &&
                            x.Status == TellerCashTransferStatus.Accepted)
                .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;
            var acceptedOutgoing = await db.TellerCashTransfers
                .Where(x => sessionIds.Contains(x.FromTellerSessionId) &&
                            x.Status == TellerCashTransferStatus.Accepted)
                .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;
            var postedTransactionCash = await db.DepositCashTransactions
                .Where(x => sessionIds.Contains(x.TellerSessionId) &&
                            x.Status == DepositCashTransactionStatus.Posted)
                .SumAsync(
                    x => x.Type == DepositCashTransactionType.Deposit ? x.Amount : -x.Amount,
                    cancellationToken);
            var postedLoanDisbursements = await db.LoanApplicationDisbursementRequests
                .Where(x => sessionIds.Contains(x.TellerSessionId ?? Guid.Empty) &&
                            x.Channel == LoanDisbursementChannel.TellerCash &&
                            x.Status == LoanDisbursementRequestStatus.Posted)
                .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;
            var postedSharePurchases = await db.SharePurchaseTransactions
                .Where(x => sessionIds.Contains(x.TellerSessionId) &&
                            x.Status == SharePurchaseStatus.Posted)
                .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;
            var expectedTotal = sessions.Sum(x => x.OpeningCash) +
                acceptedIncoming -
                acceptedOutgoing +
                postedTransactionCash -
                postedLoanDisbursements +
                postedSharePurchases;
            var countedTotal = sessions.Sum(x => x.ClosingCash ?? 0m);
            var varianceTotal = sessions.Sum(x => x.CashVariance ?? 0m);
            var varianceCount = sessions.Count(x => x.CashVariance.GetValueOrDefault() != 0);
            if (varianceCount > 0 &&
                string.IsNullOrWhiteSpace(request.CashVarianceAcknowledgementReason))
            {
                return Conflict("Acknowledge the teller cash variances before closing the branch business day.");
            }
            if (varianceCount > 0 && sessions.Any(x =>
                    x.CashVariance.GetValueOrDefault() != 0 &&
                    x.TellerUserId == actor.UserId.Value))
            {
                return Conflict("A teller cannot acknowledge their own cash variance; another authorized staff member must close the business day.");
            }

            businessDay.ExpectedCashTotal = expectedTotal;
            businessDay.CountedCashTotal = countedTotal;
            businessDay.CashVarianceTotal = varianceTotal;
            businessDay.CashVarianceCount = varianceCount;
            businessDay.CashVarianceAcknowledgementReason = varianceCount > 0
                ? request.CashVarianceAcknowledgementReason?.Trim()
                : null;
            businessDay.IsClosed = true;
            businessDay.ClosedAt = DateTimeOffset.UtcNow;
            businessDay.ClosedById = actor.UserId.Value;
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }
            return NoContent();
        }
        catch (Exception exception) when (IsSerializationFailure(exception))
        {
            return Conflict("The branch business day changed concurrently. Refresh and try again.");
        }
    }

    private async Task<IDbContextTransaction?> BeginSerializableTransactionAsync(
        CancellationToken cancellationToken) =>
        db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            : null;

    private static bool IsSerializationFailure(Exception exception) =>
        exception is PostgresException { SqlState: PostgresErrorCodes.SerializationFailure } ||
        exception is DbUpdateException
        {
            InnerException: PostgresException { SqlState: PostgresErrorCodes.SerializationFailure }
        };

    private static BranchBusinessDayResponse ToResponse(
        BranchBusinessDay businessDay,
        Branch branch,
        decimal expectedCashTotal = 0,
        decimal countedCashTotal = 0,
        decimal cashVarianceTotal = 0,
        int tellerSessionCount = 0,
        int openTellerSessionCount = 0,
        int cashVarianceCount = 0,
        string? closedByDisplayName = null) =>
        new(
            businessDay.Id,
            businessDay.BranchId,
            branch.Code,
            branch.Name,
            businessDay.BusinessDate,
            businessDay.IsClosed,
            businessDay.OpenedAt,
            businessDay.OpenedById,
            businessDay.ClosedAt,
            businessDay.ClosedById,
            FormatAmount(businessDay.ExpectedCashTotal ?? expectedCashTotal),
            FormatAmount(businessDay.CountedCashTotal ?? countedCashTotal),
            FormatAmount(businessDay.CashVarianceTotal ?? cashVarianceTotal),
            tellerSessionCount,
            openTellerSessionCount,
            businessDay.CashVarianceCount ?? cashVarianceCount,
            businessDay.CashVarianceAcknowledgementReason,
            closedByDisplayName);

    private static string FormatAmount(decimal amount) =>
        amount.ToString("0.####", CultureInfo.InvariantCulture);
}
