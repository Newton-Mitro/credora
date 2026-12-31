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
[Route("api/v1/branches/teller-sessions")]
public sealed class TellerSessionsController(
    CredoraDbContext db,
    IOrganizationContext organization,
    ICurrentActorContext actor) : ControllerBase
{
    private const decimal MaximumCashAmount = 99999999999999.9999m;

    [HttpGet("paged")]
    [Authorize(Policy = PermissionCodes.TellerSessionsAccess)]
    public async Task<ActionResult<PagedResponse<TellerSessionResponse>>> GetPaged(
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
            from session in db.TellerSessions.AsNoTracking()
            join businessDay in db.BranchBusinessDays.AsNoTracking()
                on new { session.BranchBusinessDayId, session.OrganizationId }
                equals new { BranchBusinessDayId = businessDay.Id, businessDay.OrganizationId }
            join branch in db.Branches.AsNoTracking()
                on new { businessDay.BranchId, businessDay.OrganizationId }
                equals new { BranchId = branch.Id, branch.OrganizationId }
            select new { Session = session, BusinessDay = businessDay, Branch = branch };
        if (effectiveBranchId.HasValue)
        {
            query = query.Where(x => x.BusinessDay.BranchId == effectiveBranchId.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var pageSessions = await query
            .OrderByDescending(x => x.Session.OpenedAt)
            .ThenBy(x => x.Branch.Code)
            .ThenBy(x => x.Session.Id)
            .Skip((int)pagination.Offset)
            .Take(pagination.PageSize)
            .ToListAsync(cancellationToken);
        var sessionIds = pageSessions.Select(x => x.Session.Id).ToArray();
        var tellerUserIds = pageSessions.Select(x => x.Session.TellerUserId).Distinct().ToArray();
        var tellerDisplayNames = await db.Users.AsNoTracking()
            .Where(x => tellerUserIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.DisplayName, cancellationToken);
        var incomingAmounts = await db.TellerCashTransfers
            .Where(x => sessionIds.Contains(x.ToTellerSessionId) &&
                        x.Status == TellerCashTransferStatus.Accepted)
            .GroupBy(x => x.ToTellerSessionId)
            .Select(x => new { SessionId = x.Key, Amount = x.Sum(transfer => transfer.Amount) })
            .ToDictionaryAsync(x => x.SessionId, x => x.Amount, cancellationToken);
        var outgoingAmounts = await db.TellerCashTransfers
            .Where(x => sessionIds.Contains(x.FromTellerSessionId) &&
                        x.Status == TellerCashTransferStatus.Accepted)
            .GroupBy(x => x.FromTellerSessionId)
            .Select(x => new { SessionId = x.Key, Amount = x.Sum(transfer => transfer.Amount) })
            .ToDictionaryAsync(x => x.SessionId, x => x.Amount, cancellationToken);
        var transactionAmounts = await db.DepositCashTransactions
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
        var loanDisbursementAmounts = await db.LoanApplicationDisbursementRequests
            .Where(x => sessionIds.Contains(x.TellerSessionId ?? Guid.Empty) &&
                        x.Channel == LoanDisbursementChannel.TellerCash &&
                        x.Status == LoanDisbursementRequestStatus.Posted)
            .GroupBy(x => x.TellerSessionId!.Value)
            .Select(x => new { SessionId = x.Key, Amount = x.Sum(disbursement => disbursement.Amount) })
            .ToDictionaryAsync(x => x.SessionId, x => x.Amount, cancellationToken);
        var sharePurchaseAmounts = await db.SharePurchaseTransactions
            .Where(x => sessionIds.Contains(x.TellerSessionId) &&
                        x.Status == SharePurchaseStatus.Posted)
            .GroupBy(x => x.TellerSessionId)
            .Select(x => new { SessionId = x.Key, Amount = x.Sum(purchase => purchase.Amount) })
            .ToDictionaryAsync(x => x.SessionId, x => x.Amount, cancellationToken);
        var rows = pageSessions
            .Select(x =>
            {
                var expectedCash = x.Session.OpeningCash +
                    incomingAmounts.GetValueOrDefault(x.Session.Id) -
                    outgoingAmounts.GetValueOrDefault(x.Session.Id) +
                    transactionAmounts.GetValueOrDefault(x.Session.Id) -
                    loanDisbursementAmounts.GetValueOrDefault(x.Session.Id) +
                    sharePurchaseAmounts.GetValueOrDefault(x.Session.Id);
                return new TellerSessionResponse(
                    x.Session.Id,
                    x.BusinessDay.Id,
                    x.Branch.Id,
                    x.Branch.Code,
                    x.Branch.Name,
                    x.BusinessDay.BusinessDate,
                    x.Session.TellerUserId,
                    GetTellerDisplayName(
                        tellerDisplayNames.GetValueOrDefault(x.Session.TellerUserId)),
                    x.Session.OpenedAt,
                    FormatAmount(x.Session.OpeningCash),
                    FormatAmount(expectedCash),
                    x.Session.CurrencyCode,
                    x.Session.IsClosed,
                    x.Session.ClosedAt,
                    x.Session.ClosedById,
                    x.Session.ClosingCash.HasValue
                        ? FormatAmount(x.Session.ClosingCash.Value)
                        : null,
                    x.Session.CashVariance.HasValue
                        ? FormatAmount(x.Session.CashVariance.Value)
                        : null,
                    x.Session.VarianceReason);
            })
            .ToList();

        return Ok(new PagedResponse<TellerSessionResponse>(
            rows,
            pagination.Page,
            pagination.PageSize,
            totalCount));
    }

    [HttpGet("cash-transfers/paged")]
    [Authorize(Policy = PermissionCodes.TellerSessionsAccess)]
    public async Task<ActionResult<PagedResponse<TellerCashTransferResponse>>> GetCashTransfersPaged(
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
            from transfer in db.TellerCashTransfers.AsNoTracking()
            join fromSession in db.TellerSessions.AsNoTracking()
                on new { Id = transfer.FromTellerSessionId, transfer.OrganizationId }
                equals new { fromSession.Id, fromSession.OrganizationId }
            join toSession in db.TellerSessions.AsNoTracking()
                on new { Id = transfer.ToTellerSessionId, transfer.OrganizationId }
                equals new { toSession.Id, toSession.OrganizationId }
            join businessDay in db.BranchBusinessDays.AsNoTracking()
                on new { fromSession.BranchBusinessDayId, fromSession.OrganizationId }
                equals new { BranchBusinessDayId = businessDay.Id, businessDay.OrganizationId }
            join branch in db.Branches.AsNoTracking()
                on new { businessDay.BranchId, businessDay.OrganizationId }
                equals new { BranchId = branch.Id, branch.OrganizationId }
            select new
            {
                Transfer = transfer,
                FromSession = fromSession,
                ToSession = toSession,
                BusinessDay = businessDay,
                Branch = branch
            };
        if (effectiveBranchId.HasValue)
        {
            query = query.Where(x => x.BusinessDay.BranchId == effectiveBranchId.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderByDescending(x => x.Transfer.RequestedAt)
            .ThenBy(x => x.Transfer.Id)
            .Skip((int)pagination.Offset)
            .Take(pagination.PageSize)
            .ToListAsync(cancellationToken);
        var tellerDisplayNames = await UserDisplayNameResolver.LoadAsync(
            db,
            rows.SelectMany(x => new Guid?[] { x.FromSession.TellerUserId, x.ToSession.TellerUserId }),
            cancellationToken);
        var response = rows.Select(x => ToCashTransferResponse(
            x.Transfer,
            x.FromSession,
            x.ToSession,
            x.BusinessDay,
            x.Branch,
            tellerDisplayNames)).ToList();

        return Ok(new PagedResponse<TellerCashTransferResponse>(
            response,
            pagination.Page,
            pagination.PageSize,
            totalCount));
    }

    [HttpPost("cash-transfers")]
    [Authorize(Policy = PermissionCodes.TellerSessionsTransferAccess)]
    public async Task<ActionResult<TellerCashTransferResponse>> CreateCashTransfer(
        CreateTellerCashTransferRequest request,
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
        if (request.FromTellerSessionId == Guid.Empty ||
            request.ToTellerSessionId == Guid.Empty ||
            request.FromTellerSessionId == request.ToTellerSessionId ||
            !TryParseCashAmount(request.Amount, out var amount) ||
            amount <= 0 ||
            string.IsNullOrWhiteSpace(request.Reason) ||
            request.Reason.Trim().Length > 500)
        {
            return BadRequest("Select two different sessions, enter a positive amount with at most four decimal places, and provide a reason of at most 500 characters.");
        }

        await using var transaction = await BeginSerializableTransactionAsync(cancellationToken);
        try
        {
            var sessionIds = new[] { request.FromTellerSessionId, request.ToTellerSessionId };
            var sessions = await db.TellerSessions
                .Include(x => x.BranchBusinessDay)
                .ThenInclude(x => x!.Branch)
                .Where(x => sessionIds.Contains(x.Id))
                .ToListAsync(cancellationToken);
            var fromSession = sessions.SingleOrDefault(x => x.Id == request.FromTellerSessionId);
            var toSession = sessions.SingleOrDefault(x => x.Id == request.ToTellerSessionId);
            if (fromSession is null || toSession is null)
            {
                return NotFound("Both teller sessions must belong to this organization.");
            }
            if (fromSession.TellerUserId != actor.UserId.Value)
            {
                return Forbid();
            }
            if (fromSession.IsClosed || toSession.IsClosed ||
                fromSession.BranchBusinessDay?.IsClosed != false ||
                toSession.BranchBusinessDay?.IsClosed != false ||
                fromSession.BranchBusinessDay.Branch?.IsActive != true)
            {
                return Conflict("Cash can only be transferred between open sessions on an open business day.");
            }
            if (fromSession.BranchBusinessDayId != toSession.BranchBusinessDayId ||
                !string.Equals(fromSession.CurrencyCode, toSession.CurrencyCode, StringComparison.Ordinal))
            {
                return BadRequest("Both teller sessions must belong to the same branch business day and currency.");
            }

            var acceptedIncoming = await db.TellerCashTransfers
                .Where(x => x.ToTellerSessionId == fromSession.Id &&
                            x.Status == TellerCashTransferStatus.Accepted)
                .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;
            var acceptedOutgoing = await db.TellerCashTransfers
                .Where(x => x.FromTellerSessionId == fromSession.Id &&
                            x.Status == TellerCashTransferStatus.Accepted)
                .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;
            var pendingOutgoing = await db.TellerCashTransfers
                .Where(x => x.FromTellerSessionId == fromSession.Id &&
                            x.Status == TellerCashTransferStatus.Pending)
                .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;
            var postedTransactionCash = await GetPostedTransactionCashAsync(
                fromSession.Id,
                cancellationToken);
            var pendingWithdrawals = await db.DepositCashTransactions
                .Where(x => x.TellerSessionId == fromSession.Id &&
                            x.Type == DepositCashTransactionType.Withdrawal &&
                            x.Status == DepositCashTransactionStatus.PendingApproval)
                .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;
            var pendingLoanDisbursements = await db.LoanApplicationDisbursementRequests
                .Where(x => x.TellerSessionId == fromSession.Id &&
                            x.Status == LoanDisbursementRequestStatus.Pending)
                .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;
            var availableCash = fromSession.OpeningCash +
                acceptedIncoming -
                acceptedOutgoing -
                pendingOutgoing +
                postedTransactionCash -
                pendingWithdrawals -
                pendingLoanDisbursements;
            if (amount > availableCash)
            {
                return Conflict("The transfer amount exceeds the teller's available cash.");
            }

            var cashTransfer = new TellerCashTransfer
            {
                OrganizationId = organization.OrganizationId.Value,
                FromTellerSessionId = fromSession.Id,
                ToTellerSessionId = toSession.Id,
                Amount = amount,
                Reason = request.Reason.Trim(),
                Status = TellerCashTransferStatus.Pending,
                RequestedAt = DateTimeOffset.UtcNow,
                RequestedById = actor.UserId.Value
            };
            db.TellerCashTransfers.Add(cashTransfer);
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }

            var tellerDisplayNames = await UserDisplayNameResolver.LoadAsync(
                db,
                new Guid?[] { fromSession.TellerUserId, toSession.TellerUserId },
                cancellationToken);
            return Ok(ToCashTransferResponse(
                cashTransfer,
                fromSession,
                toSession,
                fromSession.BranchBusinessDay!,
                fromSession.BranchBusinessDay!.Branch!,
                tellerDisplayNames));
        }
        catch (Exception exception) when (IsSerializationFailure(exception))
        {
            return Conflict("The teller cash balance changed concurrently. Refresh and try again.");
        }
    }

    [HttpPost("cash-transfers/{id:guid}/accept")]
    [Authorize(Policy = PermissionCodes.TellerSessionsTransferAccess)]
    public async Task<IActionResult> AcceptCashTransfer(Guid id, CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue)
        {
            return BadRequest("X-Organization-Id is required.");
        }
        if (!actor.UserId.HasValue)
        {
            return Unauthorized();
        }

        await using var transaction = await BeginSerializableTransactionAsync(cancellationToken);
        try
        {
            var transfer = await db.TellerCashTransfers.SingleOrDefaultAsync(
                x => x.Id == id,
                cancellationToken);
            if (transfer is null)
            {
                return NotFound();
            }
            if (transfer.Status != TellerCashTransferStatus.Pending)
            {
                return Conflict("Only a pending teller cash transfer can be accepted.");
            }

            var sessions = await db.TellerSessions
                .Include(x => x.BranchBusinessDay)
                .ThenInclude(x => x!.Branch)
                .Where(x => x.Id == transfer.FromTellerSessionId ||
                            x.Id == transfer.ToTellerSessionId)
                .ToListAsync(cancellationToken);
            var fromSession = sessions.SingleOrDefault(x => x.Id == transfer.FromTellerSessionId);
            var toSession = sessions.SingleOrDefault(x => x.Id == transfer.ToTellerSessionId);
            if (fromSession is null || toSession is null)
            {
                return NotFound();
            }
            if (toSession.TellerUserId != actor.UserId.Value)
            {
                return Forbid();
            }
            if (fromSession.IsClosed || toSession.IsClosed ||
                fromSession.BranchBusinessDay?.IsClosed != false ||
                toSession.BranchBusinessDay?.IsClosed != false ||
                fromSession.BranchBusinessDay.Branch?.IsActive != true)
            {
                return Conflict("Both teller sessions and their business day must remain open to accept the transfer.");
            }

            transfer.Status = TellerCashTransferStatus.Accepted;
            transfer.ResolvedAt = DateTimeOffset.UtcNow;
            transfer.ResolvedById = actor.UserId.Value;
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }
            return NoContent();
        }
        catch (Exception exception) when (IsSerializationFailure(exception))
        {
            return Conflict("The teller cash transfer changed concurrently. Refresh and try again.");
        }
    }

    [HttpPost("cash-transfers/{id:guid}/cancel")]
    [Authorize(Policy = PermissionCodes.TellerSessionsTransferAccess)]
    public async Task<IActionResult> CancelCashTransfer(Guid id, CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue)
        {
            return BadRequest("X-Organization-Id is required.");
        }
        if (!actor.UserId.HasValue)
        {
            return Unauthorized();
        }

        await using var transaction = await BeginSerializableTransactionAsync(cancellationToken);
        try
        {
            var transfer = await db.TellerCashTransfers.SingleOrDefaultAsync(
                x => x.Id == id,
                cancellationToken);
            if (transfer is null)
            {
                return NotFound();
            }
            if (transfer.Status != TellerCashTransferStatus.Pending)
            {
                return Conflict("Only a pending teller cash transfer can be cancelled.");
            }

            var fromUserId = await db.TellerSessions
                .Where(x => x.Id == transfer.FromTellerSessionId)
                .Select(x => (Guid?)x.TellerUserId)
                .SingleOrDefaultAsync(cancellationToken);
            if (fromUserId is null)
            {
                return NotFound();
            }
            if (fromUserId != actor.UserId.Value)
            {
                return Forbid();
            }

            transfer.Status = TellerCashTransferStatus.Cancelled;
            transfer.ResolvedAt = DateTimeOffset.UtcNow;
            transfer.ResolvedById = actor.UserId.Value;
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }
            return NoContent();
        }
        catch (Exception exception) when (IsSerializationFailure(exception))
        {
            return Conflict("The teller cash transfer changed concurrently. Refresh and try again.");
        }
    }

    [HttpPost]
    [Authorize(Policy = PermissionCodes.TellerSessionsOpen)]
    public async Task<ActionResult<TellerSessionResponse>> Open(
        OpenTellerSessionRequest request,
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
        if (request.BranchBusinessDayId == Guid.Empty ||
            !TryParseCashAmount(request.OpeningCash, out var openingCash))
        {
            return BadRequest("Choose an open branch business day and enter a non-negative opening cash amount with at most four decimal places.");
        }

        var organizationId = organization.OrganizationId.Value;
        var currencyCode = await db.Organizations.AsNoTracking()
            .Where(x => x.Id == organizationId)
            .Select(x => x.CurrencyCode)
            .SingleOrDefaultAsync(cancellationToken);
        if (currencyCode is null)
        {
            return NotFound("Organization not found.");
        }

        await using var transaction = await BeginSerializableTransactionAsync(cancellationToken);
        try
        {
            var businessDay = await db.BranchBusinessDays
                .Include(x => x.Branch)
                .SingleOrDefaultAsync(
                    x => x.Id == request.BranchBusinessDayId,
                    cancellationToken);
            if (businessDay is null ||
                businessDay.Branch is null ||
                !businessDay.Branch.IsActive)
            {
                return NotFound("The active branch business day was not found in this organization.");
            }
            if (!OrganizationBranchAssignment.CanSelect(
                    businessDay.BranchId,
                    actor.AssignedBranchId,
                    User))
            {
                return Forbid();
            }
            if (businessDay.IsClosed)
            {
                return Conflict("A teller session can only be opened during an open branch business day.");
            }
            if (await db.TellerSessions.AnyAsync(
                    x => x.TellerUserId == actor.UserId.Value && !x.IsClosed,
                    cancellationToken))
            {
                return Conflict("Close your current teller session before opening another.");
            }
            if (await db.TellerSessions.AnyAsync(
                    x => x.BranchBusinessDayId == businessDay.Id &&
                         x.TellerUserId == actor.UserId.Value,
                    cancellationToken))
            {
                return Conflict("A teller session has already been recorded for you on this business day.");
            }

            var session = new TellerSession
            {
                OrganizationId = organizationId,
                BranchBusinessDayId = businessDay.Id,
                TellerUserId = actor.UserId.Value,
                OpenedAt = DateTimeOffset.UtcNow,
                OpeningCash = openingCash,
                CurrencyCode = currencyCode.ToUpperInvariant()
            };
            db.TellerSessions.Add(session);
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }

            return Ok(await ToResponseAsync(session, businessDay, cancellationToken));
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "IX_teller_sessions_OrganizationId_TellerUserId"
            } or PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "IX_teller_sessions_OrganizationId_BranchBusinessDayId_TellerUserId"
            })
        {
            return Conflict("The teller already has an open session or a session on this business day.");
        }
        catch (Exception exception) when (IsSerializationFailure(exception))
        {
            return Conflict("The teller session changed concurrently. Refresh and try again.");
        }
    }

    [HttpPost("{id:guid}/close")]
    [Authorize(Policy = PermissionCodes.TellerSessionsClose)]
    public async Task<ActionResult<TellerSessionResponse>> Close(
        Guid id,
        CloseTellerSessionRequest request,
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
        if (!TryParseCashAmount(request.ClosingCash, out var closingCash))
        {
            return BadRequest("Enter a non-negative closing cash count with at most four decimal places.");
        }

        await using var transaction = await BeginSerializableTransactionAsync(cancellationToken);
        try
        {
            var session = await db.TellerSessions
                .Include(x => x.BranchBusinessDay)
                .ThenInclude(x => x!.Branch)
                .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (session is null)
            {
                return NotFound();
            }
            if (session.TellerUserId != actor.UserId.Value)
            {
                return Forbid();
            }
            if (session.IsClosed)
            {
                return Conflict("This teller session is already closed.");
            }
            if (await db.TellerCashTransfers.AnyAsync(
                    x => (x.FromTellerSessionId == session.Id ||
                          x.ToTellerSessionId == session.Id) &&
                         x.Status == TellerCashTransferStatus.Pending,
                    cancellationToken))
            {
                return Conflict("Resolve pending cash transfers before closing this teller session.");
            }
            if (await db.DepositCashTransactions.AnyAsync(
                    x => x.TellerSessionId == session.Id &&
                         x.Status == DepositCashTransactionStatus.PendingApproval,
                    cancellationToken))
            {
                return Conflict("Resolve pending deposit cash transactions before closing this teller session.");
            }
            if (await db.SharePurchaseTransactions.AnyAsync(
                    x => x.TellerSessionId == session.Id &&
                         x.Status == SharePurchaseStatus.PendingApproval,
                    cancellationToken))
            {
                return Conflict("Resolve pending share purchases before closing this teller session.");
            }
            if (await db.LoanApplicationDisbursementRequests.AnyAsync(
                    x => x.TellerSessionId == session.Id &&
                         x.Status == LoanDisbursementRequestStatus.Pending,
                    cancellationToken))
            {
                return Conflict("Resolve pending loan disbursement requests before closing this teller session.");
            }

            var expectedCash = await GetExpectedCashAsync(session.Id, session.OpeningCash, cancellationToken);
            if (closingCash != expectedCash &&
                string.IsNullOrWhiteSpace(request.VarianceReason))
            {
                return BadRequest("Explain any difference between the closing cash count and expected cash.");
            }
            if (request.VarianceReason?.Trim().Length > 500)
            {
                return BadRequest("The cash variance reason must be at most 500 characters.");
            }

            session.ClosingCash = closingCash;
            session.CashVariance = closingCash - expectedCash;
            session.VarianceReason = NormalizeOptional(request.VarianceReason);
            session.IsClosed = true;
            session.ClosedAt = DateTimeOffset.UtcNow;
            session.ClosedById = actor.UserId.Value;
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }
            return Ok(await ToResponseAsync(
                session,
                session.BranchBusinessDay!,
                cancellationToken,
                expectedCash));
        }
        catch (Exception exception) when (IsSerializationFailure(exception))
        {
            return Conflict("The teller session changed concurrently. Refresh and try again.");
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

    private static bool TryParseCashAmount(string? value, out decimal amount)
    {
        amount = 0;
        return !string.IsNullOrWhiteSpace(value) &&
            decimal.TryParse(
                value.Trim(),
                NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,
                out amount) &&
            amount >= 0 &&
            amount <= MaximumCashAmount &&
            decimal.Round(amount, 4) == amount;
    }

    private async Task<decimal> GetExpectedCashAsync(
        Guid sessionId,
        decimal openingCash,
        CancellationToken cancellationToken)
    {
        var incoming = await db.TellerCashTransfers
            .Where(x => x.ToTellerSessionId == sessionId &&
                        x.Status == TellerCashTransferStatus.Accepted)
            .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;
        var outgoing = await db.TellerCashTransfers
            .Where(x => x.FromTellerSessionId == sessionId &&
                        x.Status == TellerCashTransferStatus.Accepted)
            .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;
        var transactions = await GetPostedTransactionCashAsync(sessionId, cancellationToken);
        return openingCash + incoming - outgoing + transactions;
    }

    private async Task<decimal> GetPostedTransactionCashAsync(
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        var deposits = await db.DepositCashTransactions
            .Where(x => x.TellerSessionId == sessionId &&
                        x.Status == DepositCashTransactionStatus.Posted &&
                        x.Type == DepositCashTransactionType.Deposit)
            .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;
        var withdrawals = await db.DepositCashTransactions
            .Where(x => x.TellerSessionId == sessionId &&
                        x.Status == DepositCashTransactionStatus.Posted &&
                        x.Type == DepositCashTransactionType.Withdrawal)
            .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;
        var loanDisbursements = await db.LoanApplicationDisbursementRequests
            .Where(x => x.TellerSessionId == sessionId &&
                        x.Channel == LoanDisbursementChannel.TellerCash &&
                        x.Status == LoanDisbursementRequestStatus.Posted)
            .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;
        var sharePurchases = await db.SharePurchaseTransactions
            .Where(x => x.TellerSessionId == sessionId && x.Status == SharePurchaseStatus.Posted)
            .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;
        return deposits - withdrawals - loanDisbursements + sharePurchases;
    }

    private static string FormatAmount(decimal amount) =>
        amount.ToString("0.####", CultureInfo.InvariantCulture);

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private async Task<TellerSessionResponse> ToResponseAsync(
        TellerSession session,
        BranchBusinessDay businessDay,
        CancellationToken cancellationToken,
        decimal? expectedClosingCash = null) =>
        new TellerSessionResponse(
            session.Id,
            businessDay.Id,
            businessDay.BranchId,
            businessDay.Branch?.Code ?? string.Empty,
            businessDay.Branch?.Name ?? string.Empty,
            businessDay.BusinessDate,
            session.TellerUserId,
            GetTellerDisplayName(
                await db.Users.AsNoTracking()
                    .Where(x => x.Id == session.TellerUserId)
                    .Select(x => x.DisplayName)
                    .SingleOrDefaultAsync(cancellationToken)),
            session.OpenedAt,
            FormatAmount(session.OpeningCash),
            FormatAmount(expectedClosingCash ?? session.OpeningCash),
            session.CurrencyCode,
            session.IsClosed,
            session.ClosedAt,
            session.ClosedById,
            session.ClosingCash.HasValue ? FormatAmount(session.ClosingCash.Value) : null,
            session.CashVariance.HasValue ? FormatAmount(session.CashVariance.Value) : null,
            session.VarianceReason);

    private static string GetTellerDisplayName(string? displayName) =>
        string.IsNullOrWhiteSpace(displayName) ? "Unknown teller" : displayName.Trim();

    private static TellerCashTransferResponse ToCashTransferResponse(
        TellerCashTransfer transfer,
        TellerSession fromSession,
        TellerSession toSession,
        BranchBusinessDay businessDay,
        Branch branch,
        IReadOnlyDictionary<Guid, string> tellerDisplayNames) =>
        new(
            transfer.Id,
            businessDay.Id,
            branch.Code,
            branch.Name,
            businessDay.BusinessDate,
            fromSession.Id,
            fromSession.TellerUserId,
            toSession.Id,
            toSession.TellerUserId,
            FormatAmount(transfer.Amount),
            fromSession.CurrencyCode,
            transfer.Reason,
            transfer.Status.ToString(),
            transfer.RequestedAt,
            transfer.RequestedById,
            transfer.ResolvedAt,
            transfer.ResolvedById,
            tellerDisplayNames.GetValueOrDefault(fromSession.TellerUserId),
            tellerDisplayNames.GetValueOrDefault(toSession.TellerUserId));
}
