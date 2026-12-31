using System.Data;
using Credora.Api.Authorization;
using Credora.Api.Branches;
using Credora.Api.Contracts;
using Credora.Application.Abstractions;
using Credora.Domain.Accounting;
using Credora.Domain.Customers;
using Credora.Domain.Deposits;
using Credora.Domain.Loans;
using Credora.Domain.Memberships;
using Credora.Domain.Shares;
using Credora.Domain.Organizations;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Credora.Api.Controllers;

[ApiController]
[Route("api/v1/loan-applications")]
public sealed class LoanApplicationsController(
    CredoraDbContext db,
    IOrganizationContext organization,
    ICurrentActorContext actor,
    ILogger<LoanApplicationsController> logger) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = PermissionCodes.LoanApplicationRead)]
    public async Task<ActionResult<IReadOnlyList<LoanApplicationResponse>>> GetAll(CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");

        var applications = await db.LoanApplications.AsNoTracking().AsSplitQuery()
            .Include(x => x.EligibilityAssessments)
            .Include(x => x.Approvals)
            .Include(x => x.Guarantors)
            .Include(x => x.Collateral)
            .Include(x => x.LoanProductPolicyVersion)
            .Include(x => x.Sanction)
            .Include(x => x.DisbursementRecord)
            .Include(x => x.LoanAccount)
                .ThenInclude(account => account!.SubledgerEntries)
            .Include(x => x.LoanAccount)
                .ThenInclude(account => account!.LifecycleActions)
            .Include(x => x.ChargeReversals)
            .Include(x => x.RepaymentReversals)
            .Include(x => x.LoanAccount)
                .ThenInclude(account => account!.LifecycleActions)
            .Include(x => x.LifecycleActions)
            .Include(x => x.DisbursementRequests)
            .Include(x => x.RepaymentSchedule)
                .ThenInclude(x => x!.Installments)
                    .ThenInclude(x => x.RepaymentEntries)
                        .ThenInclude(x => x.ReceiptConfirmation)
            .Include(x => x.RestructuringRequests)
                .ThenInclude(x => x.Assessment)
            .Include(x => x.RepaymentReversals)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
        return Ok(await ToResponsesAsync(applications, cancellationToken));
    }

    [HttpGet("paged")]
    [Authorize(Policy = PermissionCodes.LoanApplicationRead)]
    public async Task<ActionResult<PagedResponse<LoanApplicationResponse>>> GetPaged(
        [FromQuery] PaginationQuery pagination,
        [FromQuery] Guid? customerId,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!pagination.IsValid) return BadRequest(PaginationQuery.InvalidMessage);

        var query = db.LoanApplications.AsNoTracking();
        if (customerId.HasValue)
        {
            query = query.Where(application => application.CustomerId == customerId.Value);
        }
        var totalCount = await query.CountAsync(cancellationToken);
        var applications = await query.AsSplitQuery()
            .Include(x => x.EligibilityAssessments)
            .Include(x => x.Approvals)
            .Include(x => x.Guarantors)
            .Include(x => x.Collateral)
            .Include(x => x.LoanProductPolicyVersion)
            .Include(x => x.Sanction)
            .Include(x => x.DisbursementRecord)
            .Include(x => x.LoanAccount)
                .ThenInclude(account => account!.SubledgerEntries)
            .Include(x => x.DisbursementRequests)
            .Include(x => x.RepaymentSchedule)
                .ThenInclude(x => x!.Installments)
                    .ThenInclude(x => x.RepaymentEntries)
                        .ThenInclude(x => x.ReceiptConfirmation)
            .Include(x => x.RestructuringRequests)
                .ThenInclude(x => x.Assessment)
            .Include(x => x.RepaymentReversals)
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Skip((int)pagination.Offset)
            .Take(pagination.PageSize)
            .ToListAsync(cancellationToken);

        return Ok(new PagedResponse<LoanApplicationResponse>(
            await ToResponsesAsync(applications, cancellationToken),
            pagination.Page,
            pagination.PageSize,
            totalCount));
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = PermissionCodes.LoanApplicationRead)]
    public async Task<ActionResult<LoanApplicationResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");

        var application = await db.LoanApplications.AsNoTracking().AsSplitQuery()
            .Include(x => x.EligibilityAssessments)
            .Include(x => x.Approvals)
            .Include(x => x.Guarantors)
            .Include(x => x.Collateral)
            .Include(x => x.LoanProductPolicyVersion)
            .Include(x => x.Sanction)
            .Include(x => x.DisbursementRecord)
            .Include(x => x.LoanAccount)
                .ThenInclude(account => account!.SubledgerEntries)
            .Include(x => x.DisbursementRequests)
            .Include(x => x.RepaymentSchedule)
                .ThenInclude(x => x!.Installments)
                    .ThenInclude(x => x.RepaymentEntries)
                        .ThenInclude(x => x.ReceiptConfirmation)
            .Include(x => x.RestructuringRequests)
                .ThenInclude(x => x.Assessment)
            .Include(x => x.RepaymentReversals)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        return application is null
            ? NotFound()
            : Ok(await ToResponseAsync(application, cancellationToken));
    }

    [HttpPost]
    [Authorize(Policy = PermissionCodes.LoanApplicationDraftCreate)]
    public async Task<ActionResult<LoanApplicationResponse>> Create(
        CreateLoanApplicationRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!OrganizationBranchAssignment.CanSelect(request.BranchId, actor.AssignedBranchId, User))
            return Forbid();
        var branchId = OrganizationBranchAssignment.ForCreate(request.BranchId, actor.AssignedBranchId);
        if (!await OrganizationBranchValidator.IsValidAsync(db, branchId, cancellationToken))
        {
            return BadRequest("The selected branch was not found in the active organization.");
        }
        if (!IsValidAmount(request.RequestedAmount))
        {
            return BadRequest("Requested amount must be positive and have at most four decimal places.");
        }

        var customerExists = await db.Customers.AnyAsync(x => x.Id == request.CustomerId, cancellationToken);
        if (!customerExists) return NotFound("Customer was not found in the active organization.");

        var product = await db.LoanProducts.SingleOrDefaultAsync(
            x => x.Id == request.LoanProductId,
            cancellationToken);
        if (product is null) return NotFound("Loan product was not found in the active organization.");
        if (!product.IsActive) return Conflict("Select an active loan product.");

        var policyVersion = await GetEffectivePolicyVersionAsync(
            product.Id, DateTimeOffset.UtcNow, cancellationToken);
        if (policyVersion is null) return Conflict("The selected loan product has no effective policy version.");

        var application = new LoanApplication
        {
            OrganizationId = organization.OrganizationId.Value,
            BranchId = branchId,
            CustomerId = request.CustomerId,
            LoanProductId = product.Id,
            ApplicationNumber = $"LA-{Guid.NewGuid():N}".ToUpperInvariant(),
            RequestedAmount = request.RequestedAmount,
            CurrencyCode = product.CurrencyCode,
            Purpose = NormalizePurpose(request.Purpose),
            Status = LoanApplicationStatus.Draft
        };
        application.AttachPolicyVersion(policyVersion.Id);
        application.LoanProductPolicyVersion = policyVersion;

        db.LoanApplications.Add(application);
        await db.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(
            nameof(GetById),
            new { id = application.Id },
            await ToResponseAsync(application, cancellationToken));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = PermissionCodes.LoanApplicationDraftCreate)]
    public async Task<ActionResult<LoanApplicationResponse>> UpdateDraft(
        Guid id,
        UpdateLoanApplicationRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!IsValidAmount(request.RequestedAmount))
        {
            return BadRequest("Requested amount must be positive and have at most four decimal places.");
        }

        var application = await db.LoanApplications
            .Include(x => x.LoanProductPolicyVersion)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (application is null) return NotFound();
        if (!OrganizationBranchAssignment.CanSelect(
                request.BranchId,
                actor.AssignedBranchId,
                User,
                application.BranchId))
            return Forbid();
        var branchId = OrganizationBranchAssignment.ForUpdate(
            request.BranchId,
            application.BranchId,
            actor.AssignedBranchId);
        if (!await OrganizationBranchValidator.IsValidAsync(db, branchId, cancellationToken))
        {
            return BadRequest("The selected branch was not found in the active organization.");
        }
        if (application.Status != LoanApplicationStatus.Draft) return Conflict("Only draft applications can be changed.");

        var customerExists = await db.Customers.AnyAsync(x => x.Id == request.CustomerId, cancellationToken);
        if (!customerExists) return NotFound("Customer was not found in the active organization.");

        var product = await db.LoanProducts.SingleOrDefaultAsync(
            x => x.Id == request.LoanProductId,
            cancellationToken);
        if (product is null) return NotFound("Loan product was not found in the active organization.");
        if (!product.IsActive && product.Id != application.LoanProductId)
        {
            return Conflict("Select an active loan product.");
        }

        var policyVersion = application.LoanProductId == product.Id
            ? application.LoanProductPolicyVersion
            : null;
        if (policyVersion is null)
        {
            policyVersion = await GetEffectivePolicyVersionAsync(
                product.Id, DateTimeOffset.UtcNow, cancellationToken);
            if (policyVersion is null) return Conflict("The selected loan product has no effective policy version.");
        }

        try
        {
            application.ReviseDraft(
                request.CustomerId,
                product.Id,
                request.RequestedAmount,
                product.CurrencyCode,
                NormalizePurpose(request.Purpose),
                policyVersion.Id);
            application.BranchId = branchId;
            application.LoanProductPolicyVersion = policyVersion;
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(exception.Message);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The draft changed while it was being updated. Reload and try again.");
        }

        return Ok(await ToResponseAsync(application, cancellationToken));
    }

    [HttpPost("{id:guid}/disbursement-records")]
    [Authorize(Policy = PermissionCodes.LoanApplicationDisbursementRequest)]
    public async Task<ActionResult<LoanApplicationResponse>> RecordDisbursement(
        Guid id,
        LoanApplicationDisbursementRecordRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (request.IdempotencyKey == Guid.Empty || !Enum.IsDefined(request.Channel))
        {
            return BadRequest("A unique request key and valid disbursement channel are required.");
        }
        if (!IsValidAmount(request.Amount))
        {
            return BadRequest("Disbursement amount must be positive and have at most four decimal places.");
        }
        if (string.IsNullOrWhiteSpace(request.Notes) || request.Notes.Trim().Length > 1000)
        {
            return BadRequest("Disbursement notes are required and cannot exceed 1000 characters.");
        }
        if (request.Channel == LoanDisbursementChannel.TellerCash &&
            (!request.TellerSessionId.HasValue || request.TellerSessionId == Guid.Empty ||
             request.FundingAccountId.HasValue ||
             !string.IsNullOrWhiteSpace(request.BankTransferReference) ||
             request.BankTransferDate.HasValue))
        {
            return BadRequest("Cash disbursements require a teller session and cannot include bank transfer details.");
        }
        if (request.Channel == LoanDisbursementChannel.BankTransfer &&
            (request.TellerSessionId.HasValue ||
             !request.FundingAccountId.HasValue ||
             string.IsNullOrWhiteSpace(request.BankTransferReference) ||
             request.BankTransferReference.Trim().Length > 200 ||
             !request.BankTransferDate.HasValue ||
             request.BankTransferDate == default))
        {
            return BadRequest("Bank disbursements require a funding account, transfer reference, and transfer date.");
        }

        await using var transaction = await BeginSerializableTransactionAsync(cancellationToken);
        try
        {
            var application = await LoadApplicationForDisbursement(id, cancellationToken);
            if (application is null) return NotFound();

            var existingRequest = await db.LoanApplicationDisbursementRequests
                .SingleOrDefaultAsync(x => x.IdempotencyKey == request.IdempotencyKey, cancellationToken);
            if (existingRequest is not null)
            {
                return existingRequest.LoanApplicationId == application.Id &&
                       existingRequest.RequestedByUserId == actor.UserId.Value &&
                       MatchesDisbursementRequest(existingRequest, request)
                    ? Ok(await ToResponseAsync(application, cancellationToken))
                    : Conflict("This disbursement request key has already been used.");
            }

            var loanReceivableAccountId = await db.LoanProducts
                .Where(x => x.Id == application.LoanProductId)
                .Select(x => x.LoanReceivableAccountId)
                .SingleOrDefaultAsync(cancellationToken);
            if (!loanReceivableAccountId.HasValue)
            {
                return Conflict("Configure an active loan receivable asset account on the loan product before requesting a payout.");
            }

            if (!await HasEligibleAssetAccountAsync(loanReceivableAccountId.Value, cancellationToken))
            {
                return Conflict("The loan receivable account must remain active and posting-enabled before requesting a payout.");
            }

            Guid fundingAccountId;
            Guid? tellerSessionId = null;
            Guid? branchId = application.BranchId;
            DateOnly? bankTransferDate = request.BankTransferDate;
            string? bankTransferReference = NormalizeOptional(request.BankTransferReference);
            if (request.Channel == LoanDisbursementChannel.TellerCash)
            {
                var session = await db.TellerSessions
                    .Include(x => x.BranchBusinessDay)
                    .ThenInclude(x => x!.Branch)
                    .SingleOrDefaultAsync(x => x.Id == request.TellerSessionId, cancellationToken);
                if (session is null) return NotFound("The teller session was not found in this organization.");
                if (session.TellerUserId != actor.UserId.Value) return Forbid();
                if (session.IsClosed || session.BranchBusinessDay?.IsClosed != false ||
                    session.BranchBusinessDay.Branch?.IsActive != true)
                {
                    return Conflict("Cash disbursements require the requesting teller's open session and branch business day.");
                }
                if (application.BranchId.HasValue &&
                    application.BranchId != session.BranchBusinessDay.BranchId)
                {
                    return Conflict("The teller session must belong to the loan application's branch.");
                }
                if (!OrganizationBranchAssignment.CanSelect(
                        session.BranchBusinessDay.BranchId,
                        actor.AssignedBranchId,
                        User,
                        session.BranchBusinessDay.BranchId))
                {
                    return Forbid();
                }
                if (!string.Equals(session.CurrencyCode, application.CurrencyCode, StringComparison.Ordinal))
                {
                    return Conflict("The teller session and loan application currencies must match.");
                }
                if (!session.BranchBusinessDay.Branch.CashAccountId.HasValue)
                {
                    return Conflict("Configure the branch's cash asset account before requesting a cash disbursement.");
                }

                fundingAccountId = session.BranchBusinessDay.Branch.CashAccountId.Value;
                tellerSessionId = session.Id;
                branchId = session.BranchBusinessDay.BranchId;
                bankTransferDate = null;
                bankTransferReference = null;
                if (fundingAccountId == loanReceivableAccountId.Value)
                {
                    return Conflict("The loan receivable and branch cash accounts must be different.");
                }

                var availableCash = await GetAvailableTellerCashAsync(session, null, cancellationToken);
                if (request.Amount > availableCash)
                {
                    return Conflict("The requested payout exceeds the teller's available cash.");
                }
            }
            else
            {
                if (!request.FundingAccountId.HasValue ||
                    !await HasEligibleAssetAccountAsync(request.FundingAccountId.Value, cancellationToken))
                {
                    return BadRequest("The bank funding account must be an active, posting-enabled asset account in this organization.");
                }
                fundingAccountId = request.FundingAccountId.Value;
                if (fundingAccountId == loanReceivableAccountId.Value ||
                    await db.Branches.AnyAsync(x => x.CashAccountId == fundingAccountId, cancellationToken))
                {
                    return BadRequest("Select a bank asset account that is different from the loan receivable and configured branch cash accounts.");
                }
                if (branchId.HasValue &&
                    !OrganizationBranchAssignment.CanSelect(
                        branchId,
                        actor.AssignedBranchId,
                        User,
                        branchId))
                {
                    return Forbid();
                }
            }

            try
            {
                application.RequestDisbursement(
                    request.IdempotencyKey,
                    request.Amount,
                    request.Channel,
                    loanReceivableAccountId.Value,
                    fundingAccountId,
                    tellerSessionId,
                    bankTransferReference,
                    bankTransferDate,
                    actor.UserId.Value,
                    DateTimeOffset.UtcNow,
                    request.Notes);
            }
            catch (InvalidOperationException exception)
            {
                return Conflict(exception.Message);
            }

            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            return Ok(await ToResponseAsync(application, cancellationToken));
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The application changed while the payout request was being recorded. Reload and try again.");
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "IX_loan_application_disbursement_requests_OrganizationId_IdempotencyKey"
            })
        {
            return Conflict("This disbursement request key has already been used.");
        }
        catch (Exception exception) when (IsSerializationFailure(exception))
        {
            return Conflict("The teller cash balance changed concurrently. Refresh and try again.");
        }
    }

    [HttpGet("{id:guid}/disbursement-options")]
    [Authorize(Policy = PermissionCodes.LoanApplicationDisbursementRequest)]
    public async Task<ActionResult<LoanApplicationDisbursementOptionsResponse>> GetDisbursementOptions(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        var application = await db.LoanApplications.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (application is null) return NotFound();
        var loanReceivableAccountId = await db.LoanProducts.AsNoTracking()
            .Where(x => x.Id == application.LoanProductId)
            .Select(x => x.LoanReceivableAccountId)
            .SingleOrDefaultAsync(cancellationToken);
        var receivableAccountConfigured = loanReceivableAccountId.HasValue &&
            await HasEligibleAssetAccountAsync(loanReceivableAccountId.Value, cancellationToken);

        var sessionQuery = db.TellerSessions.AsNoTracking()
            .Include(x => x.BranchBusinessDay)
            .ThenInclude(x => x!.Branch)
            .Where(x => x.TellerUserId == actor.UserId.Value &&
                        !x.IsClosed &&
                        x.BranchBusinessDay!.IsClosed == false &&
                        x.BranchBusinessDay.Branch!.IsActive &&
                        x.CurrencyCode == application.CurrencyCode);
        if (application.BranchId.HasValue)
        {
            sessionQuery = sessionQuery.Where(x =>
                x.BranchBusinessDay!.BranchId == application.BranchId.Value);
        }
        else if (actor.AssignedBranchId.HasValue)
        {
            sessionQuery = sessionQuery.Where(x =>
                x.BranchBusinessDay!.BranchId == actor.AssignedBranchId.Value);
        }

        var sessions = await sessionQuery
            .OrderBy(x => x.BranchBusinessDay!.BusinessDate)
            .ThenBy(x => x.OpenedAt)
            .ToListAsync(cancellationToken);
        var tellerOptions = new List<LoanDisbursementTellerSessionOption>();
        foreach (var session in sessions)
        {
            var availableCash = await GetAvailableTellerCashAsync(session, null, cancellationToken);
            if (availableCash <= 0 ||
                session.BranchBusinessDay?.Branch?.CashAccountId is not Guid cashAccountId ||
                !receivableAccountConfigured ||
                cashAccountId == loanReceivableAccountId)
            {
                continue;
            }
            tellerOptions.Add(new LoanDisbursementTellerSessionOption(
                session.Id,
                session.BranchBusinessDay.Branch.Code,
                session.BranchBusinessDay.Branch.Name,
                session.BranchBusinessDay.BusinessDate,
                session.CurrencyCode,
                availableCash,
                cashAccountId));
        }

        var cashAccountIds = await db.Branches.AsNoTracking()
            .Where(x => x.CashAccountId.HasValue)
            .Select(x => x.CashAccountId!.Value)
            .ToListAsync(cancellationToken);
        var bankAccounts = !receivableAccountConfigured
            ? []
            : await db.ChartOfAccounts.AsNoTracking()
                .Where(x => x.AccountType == ChartAccountType.Asset &&
                            x.IsActive &&
                            x.AllowDirectPosting &&
                            x.Id != loanReceivableAccountId &&
                            !cashAccountIds.Contains(x.Id))
                .OrderBy(x => x.Code)
                .Select(x => new LoanDisbursementBankAccountOption(x.Id, x.Code, x.Name))
                .ToListAsync(cancellationToken);

        return Ok(new LoanApplicationDisbursementOptionsResponse(
            receivableAccountConfigured,
            tellerOptions,
            bankAccounts));
    }

    [HttpPost("{id:guid}/disbursement-requests/{requestId:guid}/approve")]
    [Authorize(Policy = PermissionCodes.LoanApplicationApproveDisbursement)]
    public async Task<ActionResult<LoanApplicationResponse>> ApproveDisbursementRequest(
        Guid id,
        Guid requestId,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();

        await using var transaction = await BeginSerializableTransactionAsync(cancellationToken);
        try
        {
            var application = await LoadApplicationForDisbursement(id, cancellationToken);
            if (application is null) return NotFound();
            var disbursementRequest = application.DisbursementRequests
                .SingleOrDefault(x => x.Id == requestId);
            if (disbursementRequest is null) return NotFound("The disbursement request was not found.");
            if (disbursementRequest.Status == LoanDisbursementRequestStatus.Posted &&
                disbursementRequest.ResolvedByUserId == actor.UserId.Value)
            {
                return Ok(await ToResponseAsync(application, cancellationToken));
            }
            if (disbursementRequest.Status != LoanDisbursementRequestStatus.Pending)
            {
                return Conflict("Only a pending disbursement request can be approved.");
            }
            if (disbursementRequest.RequestedByUserId == actor.UserId.Value)
            {
                return Conflict("The staff member who requested the payout cannot approve it.");
            }

            DateOnly transactionDate;
            Guid? branchId = application.BranchId;
            TellerSession? tellerSession = null;
            if (disbursementRequest.Channel == LoanDisbursementChannel.TellerCash)
            {
                tellerSession = await db.TellerSessions
                    .Include(x => x.BranchBusinessDay)
                    .ThenInclude(x => x!.Branch)
                    .SingleOrDefaultAsync(x => x.Id == disbursementRequest.TellerSessionId, cancellationToken);
                if (tellerSession is null) return Conflict("The teller session is no longer available.");
                if (tellerSession.IsClosed || tellerSession.BranchBusinessDay?.IsClosed != false ||
                    tellerSession.BranchBusinessDay.Branch?.IsActive != true ||
                    tellerSession.BranchBusinessDay.Branch.CashAccountId != disbursementRequest.FundingAccountId)
                {
                    return Conflict("The teller session, business day, branch, and configured cash account must remain active to approve the payout.");
                }
                if (application.BranchId.HasValue &&
                    application.BranchId != tellerSession.BranchBusinessDay.BranchId)
                {
                    return Conflict("The payout teller session no longer matches the loan application's branch.");
                }
                if (!string.Equals(tellerSession.CurrencyCode, disbursementRequest.CurrencyCode, StringComparison.Ordinal))
                {
                    return Conflict("The teller session and loan disbursement currencies must match.");
                }
                if (!OrganizationBranchAssignment.CanSelect(
                        tellerSession.BranchBusinessDay.BranchId,
                        actor.AssignedBranchId,
                        User,
                        tellerSession.BranchBusinessDay.BranchId))
                {
                    return Forbid();
                }

                transactionDate = tellerSession.BranchBusinessDay.BusinessDate;
                branchId = tellerSession.BranchBusinessDay.BranchId;
                var availableCash = await GetAvailableTellerCashAsync(
                    tellerSession,
                    disbursementRequest.Id,
                    cancellationToken);
                if (disbursementRequest.Amount > availableCash)
                {
                    return Conflict("The payout exceeds the teller's available cash after pending cash transactions.");
                }
            }
            else
            {
                if (!disbursementRequest.BankTransferDate.HasValue ||
                    string.IsNullOrWhiteSpace(disbursementRequest.BankTransferReference))
                {
                    return Conflict("The bank payout is missing its transfer reference or date.");
                }
                transactionDate = disbursementRequest.BankTransferDate.Value;
                if (branchId.HasValue &&
                    !OrganizationBranchAssignment.CanSelect(
                        branchId,
                        actor.AssignedBranchId,
                        User,
                        branchId))
                {
                    return Forbid();
                }
            }

            var hasOpenPeriod = await db.AccountingPeriods.AnyAsync(
                period => !period.IsClosed &&
                          period.StartDate <= transactionDate &&
                          period.EndDate >= transactionDate,
                cancellationToken);
            if (!hasOpenPeriod)
            {
                return Conflict("The payout date must fall within an open accounting period.");
            }

            var product = await db.LoanProducts
                .SingleOrDefaultAsync(
                    x => x.Id == application.LoanProductId &&
                         x.OrganizationId == application.OrganizationId,
                    cancellationToken);
            if (product is null)
            {
                return Conflict("The loan product could not be found.");
            }
            if (!product.InterestIncomeAccountId.HasValue ||
                !product.ProcessingFeeIncomeAccountId.HasValue)
            {
                return Conflict("The loan product must have interest-income and processing-fee-income accounts configured.");
            }
            if (application.LoanProductPolicyVersion is null)
            {
                return Conflict("The effective loan product policy could not be found.");
            }
            var processingFeeAmount = LoanAmortizationCalculator.CalculateProcessingFee(
                disbursementRequest.Amount,
                application.LoanProductPolicyVersion.ProcessingFeePercent!.Value);
            var accountIds = new[]
            {
                disbursementRequest.LoanReceivableAccountId,
                disbursementRequest.FundingAccountId,
                product.InterestIncomeAccountId.Value,
                product.ProcessingFeeIncomeAccountId.Value
            }.Distinct().ToArray();
            var eligibleAccounts = await db.ChartOfAccounts.CountAsync(
                account => accountIds.Contains(account.Id) &&
                           account.IsActive &&
                           account.AllowDirectPosting,
                cancellationToken);
            if (accountIds.Length != 4 ||
                eligibleAccounts != 4)
            {
                return Conflict("The receivable, funding, interest-income, and processing-fee-income accounts must be distinct active posting-enabled accounts.");
            }
            var receivableAccount = await db.ChartOfAccounts.SingleAsync(
                x => x.Id == disbursementRequest.LoanReceivableAccountId,
                cancellationToken);
            var fundingAccount = await db.ChartOfAccounts.SingleAsync(
                x => x.Id == disbursementRequest.FundingAccountId,
                cancellationToken);
            var interestIncomeAccount = await db.ChartOfAccounts.SingleAsync(
                x => x.Id == product.InterestIncomeAccountId.Value,
                cancellationToken);
            var feeIncomeAccount = await db.ChartOfAccounts.SingleAsync(
                x => x.Id == product.ProcessingFeeIncomeAccountId.Value,
                cancellationToken);
            if (receivableAccount.AccountType != ChartAccountType.Asset ||
                fundingAccount.AccountType != ChartAccountType.Asset ||
                interestIncomeAccount.AccountType != ChartAccountType.Income ||
                feeIncomeAccount.AccountType != ChartAccountType.Income)
            {
                return Conflict("The loan receivable and funding accounts must be assets, and income mappings must be income accounts.");
            }
            if (disbursementRequest.Channel == LoanDisbursementChannel.BankTransfer &&
                await db.Branches.AnyAsync(
                    branch => branch.CashAccountId == disbursementRequest.FundingAccountId,
                    cancellationToken))
            {
                return Conflict("The selected bank funding account is configured as a branch cash account.");
            }

            var voucherId = Guid.NewGuid();
            var postingId = Guid.NewGuid();
            var description = $"Loan disbursement {application.ApplicationNumber}";
            var lines = new List<JournalVoucherLine>
            {
                new JournalVoucherLine
                {
                    Id = Guid.NewGuid(),
                    OrganizationId = application.OrganizationId,
                    JournalVoucherId = voucherId,
                    ChartOfAccountId = disbursementRequest.LoanReceivableAccountId,
                    Side = JournalEntrySide.Debit,
                    Amount = disbursementRequest.Amount + processingFeeAmount,
                    Description = description
                },
                new JournalVoucherLine
                {
                    Id = Guid.NewGuid(),
                    OrganizationId = application.OrganizationId,
                    JournalVoucherId = voucherId,
                    ChartOfAccountId = disbursementRequest.FundingAccountId,
                    Side = JournalEntrySide.Credit,
                    Amount = disbursementRequest.Amount,
                    Description = description
                }
            };
            if (processingFeeAmount > 0)
            {
                lines.Add(new JournalVoucherLine
                {
                    Id = Guid.NewGuid(),
                    OrganizationId = application.OrganizationId,
                    JournalVoucherId = voucherId,
                    ChartOfAccountId = product.ProcessingFeeIncomeAccountId.Value,
                    Side = JournalEntrySide.Credit,
                    Amount = processingFeeAmount,
                    Description = $"{description} - processing fee"
                });
            }
            var voucher = new JournalVoucher
            {
                Id = voucherId,
                OrganizationId = application.OrganizationId,
                BranchId = branchId,
                TransactionDate = transactionDate,
                Description = description,
                Reference = $"LND-{disbursementRequest.Id:N}".ToUpperInvariant(),
                CurrencyCode = disbursementRequest.CurrencyCode,
                Status = JournalVoucherStatus.Posted,
                CreatedById = disbursementRequest.RequestedByUserId,
                Lines = lines
            };
            var posting = new JournalPosting
            {
                Id = postingId,
                OrganizationId = application.OrganizationId,
                BranchId = branchId,
                JournalVoucherId = voucherId,
                PostingDate = transactionDate,
                PostedAt = DateTimeOffset.UtcNow,
                PostedById = actor.UserId.Value,
                IdempotencyKey = disbursementRequest.IdempotencyKey,
                Entries = lines.Select(line => new JournalLedgerEntry
                {
                    OrganizationId = application.OrganizationId,
                    BranchId = branchId,
                    JournalPostingId = postingId,
                    JournalVoucherLineId = line.Id,
                    ChartOfAccountId = line.ChartOfAccountId,
                    Side = line.Side,
                    Amount = line.Amount,
                    Description = line.Description
                }).ToList()
            };
            voucher.Posting = posting;
            var disbursementRecord = application.ApproveDisbursementRequest(
                disbursementRequest.Id,
                actor.UserId.Value,
                posting.PostedAt,
                transactionDate,
                posting.Id);
            db.LoanApplicationDisbursementRecords.Add(disbursementRecord);
            var loanAccount = LoanAccount.OpenFromPostedDisbursement(
                application,
                product,
                processingFeeAmount,
                branchId,
                actor.UserId.Value,
                posting.PostedAt);
            application.LoanAccount = loanAccount;
            db.LoanAccounts.Add(loanAccount);
            var repaymentSchedule = application.GeneratePolicyBasedRepaymentSchedule(
                application.LoanProductPolicyVersion,
                actor.UserId.Value,
                posting.PostedAt);
            db.LoanApplicationRepaymentSchedules.Add(repaymentSchedule);
            db.JournalVouchers.Add(voucher);
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            return Ok(await ToResponseAsync(application, cancellationToken));
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(exception.Message);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The application or teller balance changed while approving the payout. Reload and try again.");
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "IX_journal_postings_OrganizationId_IdempotencyKey"
            })
        {
            return Conflict("This payout request already has a journal posting.");
        }
        catch (Exception exception) when (IsSerializationFailure(exception))
        {
            return Conflict("The teller cash balance changed concurrently. Refresh and try again.");
        }
    }

    [HttpPost("{id:guid}/disbursement-requests/{requestId:guid}/reject")]
    [Authorize(Policy = PermissionCodes.LoanApplicationApproveDisbursement)]
    public async Task<ActionResult<LoanApplicationResponse>> RejectDisbursementRequest(
        Guid id,
        Guid requestId,
        RejectLoanApplicationDisbursementRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length > 500)
        {
            return BadRequest("A rejection reason is required and cannot exceed 500 characters.");
        }

        var application = await LoadApplicationForDisbursement(id, cancellationToken);
        if (application is null) return NotFound();
        var disbursementRequest = application.DisbursementRequests
            .SingleOrDefault(x => x.Id == requestId);
        if (disbursementRequest is null) return NotFound("The disbursement request was not found.");
        if (disbursementRequest.Status == LoanDisbursementRequestStatus.Rejected &&
            disbursementRequest.ResolvedByUserId == actor.UserId.Value &&
            disbursementRequest.RejectionReason == request.Reason.Trim())
        {
            return Ok(await ToResponseAsync(application, cancellationToken));
        }

        try
        {
            application.RejectDisbursementRequest(
                disbursementRequest.Id,
                actor.UserId.Value,
                DateTimeOffset.UtcNow,
                request.Reason);
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(exception.Message);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The payout request was resolved by another staff member. Reload and try again.");
        }

        return Ok(await ToResponseAsync(application, cancellationToken));
    }

    [HttpPost("{id:guid}/repayment-schedules")]
    [Authorize(Policy = PermissionCodes.LoanApplicationRepaymentScheduleAccess)]
    public async Task<ActionResult<LoanApplicationResponse>> RecordRepaymentSchedule(
        Guid id,
        LoanApplicationRepaymentScheduleRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (request.Installments is null || request.Installments.Count == 0)
        {
            return BadRequest("At least one installment is required.");
        }
        if (request.Installments.Any(x => !IsValidAmount(x.PrincipalAmount)))
        {
            return BadRequest("Each installment amount must be positive and have at most four decimal places.");
        }
        if (request.Installments.Any(x => x.DueDate == default))
        {
            return BadRequest("Each installment due date is required.");
        }
        if (string.IsNullOrWhiteSpace(request.Notes) || request.Notes.Trim().Length > 1000)
        {
            return BadRequest("Schedule notes are required and cannot exceed 1000 characters.");
        }

        var application = await db.LoanApplications.AsSplitQuery()
            .Include(x => x.EligibilityAssessments)
            .Include(x => x.LoanProductPolicyVersion)
            .Include(x => x.Approvals)
            .Include(x => x.Guarantors)
            .Include(x => x.Collateral)
            .Include(x => x.Sanction)
            .Include(x => x.DisbursementRecord)
            .Include(x => x.LoanAccount)
                .ThenInclude(account => account!.SubledgerEntries)
            .Include(x => x.DisbursementRequests)
            .Include(x => x.RepaymentSchedule)
                .ThenInclude(x => x!.Installments)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (application is null) return NotFound();

        try
        {
            application.RecordRepaymentSchedule(
                request.Installments
                    .Select(x => new LoanApplicationRepaymentInstallmentInput(x.DueDate, x.PrincipalAmount))
                    .ToList(),
                actor.UserId.Value,
                DateTimeOffset.UtcNow,
                request.Notes);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(exception.Message);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The application changed while the repayment schedule was being saved. Reload and try again.");
        }

        return Ok(await ToResponseAsync(application, cancellationToken));
    }

    [HttpPost("{id:guid}/repayment-schedules/installments/{installmentId:guid}/assess-late-fee")]
    [Authorize(Policy = PermissionCodes.LoanApplicationLateFeeAssessmentAccess)]
    public async Task<ActionResult<LoanApplicationResponse>> AssessLateFee(
        Guid id,
        Guid installmentId,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();

        await using var transaction = await BeginSerializableTransactionAsync(cancellationToken);
        try
        {
            var application = await LoadApplicationForDisbursement(id, cancellationToken);
            if (application is null) return NotFound();
            var account = application.LoanAccount;
            var schedule = application.RepaymentSchedule;
            var installment = schedule?.Installments.SingleOrDefault(x => x.Id == installmentId);
            if (account is null || schedule is null || installment is null)
            {
                return NotFound("The loan account or scheduled installment was not found.");
            }
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var overdueFrom = installment.DueDate.AddDays(schedule.GracePeriodDays);
            if (today <= overdueFrom)
            {
                return Conflict("The installment is still within its policy grace period.");
            }
            var confirmedAmount = installment.RepaymentEntries
                .Where(x => x.ReceiptConfirmation is not null)
                .Sum(x => x.Amount);
            if (confirmedAmount >= installment.ScheduledAmount)
            {
                return Conflict("The installment is fully repaid and cannot receive a late fee.");
            }
            if (!schedule.LateFeePercent.HasValue ||
                !account.LateFeeIncomeAccountId.HasValue ||
                !account.LoanReceivableAccountId.HasValue)
            {
                return Conflict("The loan account and schedule require late-fee receivable and income mappings.");
            }
            if (!await db.AccountingPeriods.AnyAsync(
                    period => !period.IsClosed &&
                              period.StartDate <= today &&
                              period.EndDate >= today,
                    cancellationToken))
            {
                return Conflict("The late-fee assessment date must fall within an open accounting period.");
            }
            if (account.SubledgerEntries.Any(x =>
                    x.RepaymentInstallmentId == installmentId &&
                    x.Type == LoanAccountSubledgerEntryType.ChargeAssessment))
            {
                return Ok(await ToResponseAsync(application, cancellationToken));
            }

            var voucherId = Guid.NewGuid();
            var postingId = Guid.NewGuid();
            var description = $"Loan late fee {application.ApplicationNumber} installment {installment.InstallmentNumber}";
            var feePreview = decimal.Round(
                (installment.ScheduledAmount - confirmedAmount) * schedule.LateFeePercent.Value / 100m,
                4,
                MidpointRounding.AwayFromZero);
            if (feePreview <= 0)
            {
                return Conflict("The overdue installment does not produce a positive late fee.");
            }
            var lines = new[]
            {
                new JournalVoucherLine
                {
                    Id = Guid.NewGuid(),
                    OrganizationId = application.OrganizationId,
                    JournalVoucherId = voucherId,
                    ChartOfAccountId = account.LoanReceivableAccountId.Value,
                    Side = JournalEntrySide.Debit,
                    Amount = feePreview,
                    Description = description
                },
                new JournalVoucherLine
                {
                    Id = Guid.NewGuid(),
                    OrganizationId = application.OrganizationId,
                    JournalVoucherId = voucherId,
                    ChartOfAccountId = account.LateFeeIncomeAccountId.Value,
                    Side = JournalEntrySide.Credit,
                    Amount = feePreview,
                    Description = description
                }
            };
            var voucher = new JournalVoucher
            {
                Id = voucherId,
                OrganizationId = application.OrganizationId,
                BranchId = account.BranchId,
                TransactionDate = today,
                Description = description,
                Reference = $"LNF-{account.Id:N}".ToUpperInvariant(),
                CurrencyCode = account.CurrencyCode,
                Status = JournalVoucherStatus.Posted,
                CreatedById = actor.UserId.Value,
                Lines = lines
            };
            var posting = new JournalPosting
            {
                Id = postingId,
                OrganizationId = application.OrganizationId,
                BranchId = account.BranchId,
                JournalVoucherId = voucherId,
                PostingDate = today,
                PostedAt = DateTimeOffset.UtcNow,
                PostedById = actor.UserId.Value,
                IdempotencyKey = installment.Id,
                Entries = lines.Select(line => new JournalLedgerEntry
                {
                    OrganizationId = application.OrganizationId,
                    BranchId = account.BranchId,
                    JournalPostingId = postingId,
                    JournalVoucherLineId = line.Id,
                    ChartOfAccountId = line.ChartOfAccountId,
                    Side = line.Side,
                    Amount = line.Amount,
                    Description = line.Description
                }).ToList()
            };
            voucher.Posting = posting;
            var entry = account.AssessLateFee(
                installment,
                schedule.LateFeePercent.Value,
                installment.Id,
                posting.Id,
                actor.UserId.Value,
                posting.PostedAt);
            db.JournalVouchers.Add(voucher);
            db.LoanAccountSubledgerEntries.Add(entry);
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            return Ok(await ToResponseAsync(application, cancellationToken));
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(exception.Message);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation
            })
        {
            return Conflict("This late fee has already been assessed.");
        }
        catch (Exception exception) when (IsSerializationFailure(exception))
        {
            return Conflict("The loan changed concurrently. Refresh and try again.");
        }
    }

    [HttpPost("{id:guid}/repayment-schedules/installments/{installmentId:guid}/accrue-interest")]
    [Authorize(Policy = PermissionCodes.LoanApplicationInterestAccrualAccess)]
    public async Task<ActionResult<LoanApplicationResponse>> AccrueScheduledInterest(
        Guid id,
        Guid installmentId,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();

        await using var transaction = await BeginSerializableTransactionAsync(cancellationToken);
        try
        {
            var application = await LoadApplicationForDisbursement(id, cancellationToken);
            if (application is null) return NotFound();
            var account = application.LoanAccount;
            var schedule = application.RepaymentSchedule;
            var installment = schedule?.Installments.SingleOrDefault(x => x.Id == installmentId);
            if (account is null || schedule is null || installment is null)
            {
                return NotFound("The loan account or scheduled installment was not found.");
            }
            if (account.Status != LoanAccountStatus.Active)
            {
                return Conflict("Interest can only be accrued on an active loan account.");
            }
            if (installment.DueDate > DateOnly.FromDateTime(DateTime.UtcNow))
            {
                return Conflict("Scheduled interest can only be accrued on or after the installment due date.");
            }
            if (!await db.AccountingPeriods.AnyAsync(
                    period => !period.IsClosed &&
                              period.StartDate <= installment.DueDate &&
                              period.EndDate >= installment.DueDate,
                    cancellationToken))
            {
                return Conflict("The installment due date must fall within an open accounting period.");
            }
            if (!account.LoanReceivableAccountId.HasValue ||
                !account.InterestIncomeAccountId.HasValue)
            {
                return Conflict("The loan account does not have receivable and interest-income mappings.");
            }
            var existingEntry = account.SubledgerEntries
                .SingleOrDefault(x => x.RepaymentInstallmentId == installmentId);
            if (existingEntry is not null)
            {
                return Ok(await ToResponseAsync(application, cancellationToken));
            }
            if (installment.InterestAmount <= 0)
            {
                return Conflict("This installment has no scheduled interest.");
            }

            var voucherId = Guid.NewGuid();
            var postingId = Guid.NewGuid();
            var description = $"Loan interest accrual {application.ApplicationNumber} installment {installment.InstallmentNumber}";
            var lines = new[]
            {
                new JournalVoucherLine
                {
                    Id = Guid.NewGuid(),
                    OrganizationId = application.OrganizationId,
                    JournalVoucherId = voucherId,
                    ChartOfAccountId = account.LoanReceivableAccountId.Value,
                    Side = JournalEntrySide.Debit,
                    Amount = installment.InterestAmount,
                    Description = description
                },
                new JournalVoucherLine
                {
                    Id = Guid.NewGuid(),
                    OrganizationId = application.OrganizationId,
                    JournalVoucherId = voucherId,
                    ChartOfAccountId = account.InterestIncomeAccountId.Value,
                    Side = JournalEntrySide.Credit,
                    Amount = installment.InterestAmount,
                    Description = description
                }
            };
            var voucher = new JournalVoucher
            {
                Id = voucherId,
                OrganizationId = application.OrganizationId,
                BranchId = account.BranchId,
                TransactionDate = installment.DueDate,
                Description = description,
                Reference = $"LNA-{account.Id:N}".ToUpperInvariant(),
                CurrencyCode = account.CurrencyCode,
                Status = JournalVoucherStatus.Posted,
                CreatedById = actor.UserId.Value,
                Lines = lines
            };
            var posting = new JournalPosting
            {
                Id = postingId,
                OrganizationId = application.OrganizationId,
                BranchId = account.BranchId,
                JournalVoucherId = voucherId,
                PostingDate = installment.DueDate,
                PostedAt = DateTimeOffset.UtcNow,
                PostedById = actor.UserId.Value,
                IdempotencyKey = installment.Id,
                Entries = lines.Select(line => new JournalLedgerEntry
                {
                    OrganizationId = application.OrganizationId,
                    BranchId = account.BranchId,
                    JournalPostingId = postingId,
                    JournalVoucherLineId = line.Id,
                    ChartOfAccountId = line.ChartOfAccountId,
                    Side = line.Side,
                    Amount = line.Amount,
                    Description = line.Description
                }).ToList()
            };
            voucher.Posting = posting;
            var entry = account.AccrueScheduledInterest(
                installment,
                installment.Id,
                posting.Id,
                actor.UserId.Value,
                posting.PostedAt);
            db.JournalVouchers.Add(voucher);
            db.LoanAccountSubledgerEntries.Add(entry);
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            return Ok(await ToResponseAsync(application, cancellationToken));
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(exception.Message);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The loan changed while interest was being accrued. Reload and try again.");
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation
            })
        {
            return Conflict("This installment interest has already been accrued.");
        }
        catch (Exception exception) when (IsSerializationFailure(exception))
        {
            return Conflict("The loan changed concurrently. Refresh and try again.");
        }
    }

    [HttpPost("{id:guid}/repayment-entries")]
    [Authorize(Policy = PermissionCodes.LoanApplicationRepaymentAccess)]
    public async Task<ActionResult<LoanApplicationResponse>> RecordRepaymentEntry(
        Guid id,
        LoanApplicationRepaymentEntryRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (request.IdempotencyKey == Guid.Empty)
        {
            return BadRequest("A unique repayment request key is required.");
        }
        if (!IsValidAmount(request.Amount))
        {
            return BadRequest("Repayment amount must be positive and have at most four decimal places.");
        }
        if (request.PaymentDate == default)
        {
            return BadRequest("A repayment date is required.");
        }
        if (string.IsNullOrWhiteSpace(request.Notes) || request.Notes.Trim().Length > 1000)
        {
            return BadRequest("Repayment notes are required and cannot exceed 1000 characters.");
        }
        if (!request.FundingAccountId.HasValue)
        {
            return BadRequest("A repayment funding account is required.");
        }
        if (request.Channel == LoanRepaymentChannel.TellerCash && !request.TellerSessionId.HasValue)
        {
            return BadRequest("A teller session is required for teller-cash repayments.");
        }
        if (request.Channel == LoanRepaymentChannel.BankTransfer &&
            (string.IsNullOrWhiteSpace(request.BankTransferReference) ||
             request.BankTransferReference.Trim().Length > 200))
        {
            return BadRequest("A bank transfer reference is required and cannot exceed 200 characters.");
        }

        var application = await db.LoanApplications.AsSplitQuery()
            .Include(x => x.EligibilityAssessments)
            .Include(x => x.LoanProductPolicyVersion)
            .Include(x => x.Approvals)
            .Include(x => x.Guarantors)
            .Include(x => x.Collateral)
            .Include(x => x.Sanction)
            .Include(x => x.DisbursementRecord)
            .Include(x => x.LoanAccount)
                .ThenInclude(account => account!.SubledgerEntries)
            .Include(x => x.DisbursementRequests)
            .Include(x => x.RepaymentSchedule)
                .ThenInclude(x => x!.Installments)
                    .ThenInclude(x => x.RepaymentEntries)
                        .ThenInclude(x => x.ReceiptConfirmation)
            .Include(x => x.RestructuringRequests)
                .ThenInclude(x => x.Assessment)
            .Include(x => x.RepaymentReversals)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (application is null) return NotFound();

        try
        {
            application.RecordRepaymentEntry(
                request.InstallmentId,
                request.Amount,
                request.PaymentDate,
                request.IdempotencyKey,
                actor.UserId.Value,
                DateTimeOffset.UtcNow,
                request.Notes,
                request.Channel,
                request.FundingAccountId,
                request.TellerSessionId,
                request.BankTransferReference);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(exception.Message);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The application changed while the repayment entry was being saved. Reload and try again.");
        }

        return Ok(await ToResponseAsync(application, cancellationToken));
    }

    [HttpPost("{id:guid}/repayment-entries/{entryId:guid}/confirm-receipt")]
    [Authorize(Policy = PermissionCodes.LoanApplicationRepaymentConfirmationAccess)]
    public async Task<ActionResult<LoanApplicationResponse>> ConfirmRepaymentEntryReceipt(
        Guid id,
        Guid entryId,
        LoanApplicationRepaymentReceiptConfirmationRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.EvidenceNotes) || request.EvidenceNotes.Trim().Length > 1000)
        {
            return BadRequest("Receipt evidence notes are required and cannot exceed 1000 characters.");
        }

        await using var transaction = await BeginSerializableTransactionAsync(cancellationToken);
        try
        {
            var application = await LoadApplicationForDisbursement(id, cancellationToken);
            if (application is null) return NotFound();
            var account = application.LoanAccount;
            var entry = application.RepaymentSchedule?.Installments
                .SelectMany(x => x.RepaymentEntries)
                .SingleOrDefault(x => x.Id == entryId);
            var installment = application.RepaymentSchedule?.Installments
                .SingleOrDefault(x => x.RepaymentEntries.Any(y => y.Id == entryId));
            if (account is null || entry is null || installment is null)
            {
                return NotFound("The loan account or repayment entry was not found.");
            }
            if (entry.ReceiptConfirmation is not null)
            {
                return Ok(await ToResponseAsync(application, cancellationToken));
            }
            if (!entry.FundingAccountId.HasValue ||
                !account.LoanReceivableAccountId.HasValue)
            {
                return Conflict("The repayment and loan account require valid funding and receivable accounts.");
            }
            if (!await db.AccountingPeriods.AnyAsync(
                    period => !period.IsClosed &&
                              period.StartDate <= entry.PaymentDate &&
                              period.EndDate >= entry.PaymentDate,
                    cancellationToken))
            {
                return Conflict("The repayment date must fall within an open accounting period.");
            }
            if (entry.Channel == LoanRepaymentChannel.TellerCash)
            {
                if (!entry.TellerSessionId.HasValue)
                {
                    return Conflict("A teller session is required for teller-cash repayment.");
                }
                var session = await db.TellerSessions
                    .Include(x => x.BranchBusinessDay)
                        .ThenInclude(x => x!.Branch)
                    .SingleOrDefaultAsync(x => x.Id == entry.TellerSessionId.Value, cancellationToken);
                if (session is null ||
                    session.IsClosed ||
                    session.BranchBusinessDay?.IsClosed != false ||
                    session.BranchBusinessDay.Branch?.IsActive != true ||
                    session.BranchBusinessDay.Branch.CashAccountId != entry.FundingAccountId ||
                    !string.Equals(session.CurrencyCode, account.CurrencyCode, StringComparison.Ordinal))
                {
                    return Conflict("The teller session, branch cash account, and repayment currency must remain active.");
                }
            }
            var fundingAccount = await db.ChartOfAccounts.SingleOrDefaultAsync(
                x => x.Id == entry.FundingAccountId.Value &&
                     x.AccountType == ChartAccountType.Asset &&
                     x.IsActive &&
                     x.AllowDirectPosting,
                cancellationToken);
            var receivableAccount = await db.ChartOfAccounts.SingleOrDefaultAsync(
                x => x.Id == account.LoanReceivableAccountId.Value &&
                     x.AccountType == ChartAccountType.Asset &&
                     x.IsActive &&
                     x.AllowDirectPosting,
                cancellationToken);
            if (fundingAccount is null || receivableAccount is null)
            {
                return Conflict("The repayment funding and loan receivable accounts must be active posting-enabled assets.");
            }
            if (entry.Channel == LoanRepaymentChannel.BankTransfer &&
                (string.IsNullOrWhiteSpace(entry.BankTransferReference) ||
                 await db.Branches.AnyAsync(x => x.CashAccountId == entry.FundingAccountId.Value, cancellationToken)))
            {
                return Conflict("A bank repayment must use a bank asset account and transfer reference.");
            }

            application.ConfirmRepaymentEntryReceipt(
                entryId,
                actor.UserId.Value,
                DateTimeOffset.UtcNow,
                request.EvidenceNotes);

            var voucherId = Guid.NewGuid();
            var postingId = Guid.NewGuid();
            var description = $"Loan repayment {application.ApplicationNumber} installment {installment.InstallmentNumber}";
            var lines = new[]
            {
                new JournalVoucherLine
                {
                    Id = Guid.NewGuid(),
                    OrganizationId = application.OrganizationId,
                    JournalVoucherId = voucherId,
                    ChartOfAccountId = entry.FundingAccountId.Value,
                    Side = JournalEntrySide.Debit,
                    Amount = entry.Amount,
                    Description = description
                },
                new JournalVoucherLine
                {
                    Id = Guid.NewGuid(),
                    OrganizationId = application.OrganizationId,
                    JournalVoucherId = voucherId,
                    ChartOfAccountId = account.LoanReceivableAccountId.Value,
                    Side = JournalEntrySide.Credit,
                    Amount = entry.Amount,
                    Description = description
                }
            };
            var voucher = new JournalVoucher
            {
                Id = voucherId,
                OrganizationId = application.OrganizationId,
                BranchId = account.BranchId,
                TransactionDate = entry.PaymentDate,
                Description = description,
                Reference = entry.Channel == LoanRepaymentChannel.BankTransfer
                    ? entry.BankTransferReference
                    : $"TELLER-{entry.TellerSessionId:N}".ToUpperInvariant(),
                CurrencyCode = account.CurrencyCode,
                Status = JournalVoucherStatus.Posted,
                CreatedById = actor.UserId.Value,
                Lines = lines
            };
            var posting = new JournalPosting
            {
                Id = postingId,
                OrganizationId = application.OrganizationId,
                BranchId = account.BranchId,
                JournalVoucherId = voucherId,
                PostingDate = entry.PaymentDate,
                PostedAt = DateTimeOffset.UtcNow,
                PostedById = actor.UserId.Value,
                IdempotencyKey = entry.IdempotencyKey,
                Entries = lines.Select(line => new JournalLedgerEntry
                {
                    OrganizationId = application.OrganizationId,
                    BranchId = account.BranchId,
                    JournalPostingId = postingId,
                    JournalVoucherLineId = line.Id,
                    ChartOfAccountId = line.ChartOfAccountId,
                    Side = line.Side,
                    Amount = line.Amount,
                    Description = line.Description
                }).ToList()
            };
            voucher.Posting = posting;
            var subledgerEntry = account.ApplyConfirmedRepayment(
                entry,
                installment,
                posting.Id,
                actor.UserId.Value,
                posting.PostedAt);
            db.JournalVouchers.Add(voucher);
            db.LoanAccountSubledgerEntries.Add(subledgerEntry);
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            return Ok(await ToResponseAsync(application, cancellationToken));
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(exception.Message);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The repayment changed while receipt was being confirmed. Reload and try again.");
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation
            })
        {
            return Conflict("This repayment has already been posted.");
        }
        catch (Exception exception) when (IsSerializationFailure(exception))
        {
            return Conflict("The repayment changed concurrently. Refresh and try again.");
        }
    }

    [HttpPost("{id:guid}/repayment-reversals")]
    [Authorize(Policy = PermissionCodes.LoanApplicationRepaymentReversalRequest)]
    public async Task<ActionResult<LoanApplicationResponse>> RecordRepaymentReversal(
        Guid id,
        LoanApplicationRepaymentReversalRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (request.IdempotencyKey == Guid.Empty ||
            request.RepaymentEntryId == Guid.Empty ||
            request.ReversalDate == default ||
            string.IsNullOrWhiteSpace(request.Reason) ||
            request.Reason.Trim().Length > 1000)
        {
            return BadRequest("Reversal entry, key, date, and reason are required.");
        }

        var application = await LoadApplicationForDisbursement(id, cancellationToken);
        if (application is null) return NotFound();
        try
        {
            application.RecordRepaymentReversal(
                request.RepaymentEntryId,
                request.IdempotencyKey,
                request.ReversalDate,
                actor.UserId.Value,
                DateTimeOffset.UtcNow,
                request.Reason);
            await db.SaveChangesAsync(cancellationToken);
            return Ok(await ToResponseAsync(application, cancellationToken));
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(exception.Message);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The repayment changed while the reversal was being recorded.");
        }
    }

    [HttpPost("{id:guid}/repayment-reversals/{reversalId:guid}/approve")]
    [Authorize(Policy = PermissionCodes.LoanApplicationApproveRepaymentReversal)]
    public async Task<ActionResult<LoanApplicationResponse>> ApproveRepaymentReversal(
        Guid id,
        Guid reversalId,
        LoanApplicationRepaymentReversalApprovalRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.ApprovalNotes) ||
            request.ApprovalNotes.Trim().Length > 1000)
        {
            return BadRequest("Repayment reversal approval notes are required.");
        }

        await using var transaction = await BeginSerializableTransactionAsync(cancellationToken);
        try
        {
            var application = await LoadApplicationForDisbursement(id, cancellationToken);
            if (application is null) return NotFound();
            var account = application.LoanAccount;
            var reversal = application.RepaymentReversals.SingleOrDefault(x => x.Id == reversalId);
            if (account is null || reversal is null)
            {
                return NotFound("The loan account or repayment reversal was not found.");
            }
            if (!await db.AccountingPeriods.AnyAsync(
                    period => !period.IsClosed &&
                              period.StartDate <= reversal.ReversalDate &&
                              period.EndDate >= reversal.ReversalDate,
                    cancellationToken))
            {
                return Conflict("The reversal date must fall within an open accounting period.");
            }
            var entry = application.RepaymentSchedule?.Installments
                .SelectMany(x => x.RepaymentEntries)
                .SingleOrDefault(x => x.Id == reversal.RepaymentEntryId);
            if (entry is null ||
                entry.ReceiptConfirmation is null ||
                !entry.FundingAccountId.HasValue ||
                !account.LoanReceivableAccountId.HasValue)
            {
                return Conflict("The confirmed repayment and its funding and receivable accounts are required.");
            }
            var fundingAccount = await db.ChartOfAccounts.SingleOrDefaultAsync(
                x => x.Id == entry.FundingAccountId.Value &&
                     x.AccountType == ChartAccountType.Asset &&
                     x.IsActive &&
                     x.AllowDirectPosting,
                cancellationToken);
            var receivableAccount = await db.ChartOfAccounts.SingleOrDefaultAsync(
                x => x.Id == account.LoanReceivableAccountId.Value &&
                     x.AccountType == ChartAccountType.Asset &&
                     x.IsActive &&
                     x.AllowDirectPosting,
                cancellationToken);
            if (fundingAccount is null || receivableAccount is null)
            {
                return Conflict("The reversal funding and receivable accounts must be active posting-enabled assets.");
            }

            var approved = application.ApproveRepaymentReversal(
                reversalId,
                actor.UserId.Value,
                DateTimeOffset.UtcNow,
                request.ApprovalNotes);

            var voucherId = Guid.NewGuid();
            var postingId = Guid.NewGuid();
            var description = $"Loan repayment reversal {application.ApplicationNumber}";
            var lines = new[]
            {
                new JournalVoucherLine
                {
                    Id = Guid.NewGuid(),
                    OrganizationId = application.OrganizationId,
                    JournalVoucherId = voucherId,
                    ChartOfAccountId = account.LoanReceivableAccountId.Value,
                    Side = JournalEntrySide.Debit,
                    Amount = approved.Amount,
                    Description = description
                },
                new JournalVoucherLine
                {
                    Id = Guid.NewGuid(),
                    OrganizationId = application.OrganizationId,
                    JournalVoucherId = voucherId,
                    ChartOfAccountId = entry.FundingAccountId.Value,
                    Side = JournalEntrySide.Credit,
                    Amount = approved.Amount,
                    Description = description
                }
            };
            var voucher = new JournalVoucher
            {
                Id = voucherId,
                OrganizationId = application.OrganizationId,
                BranchId = account.BranchId,
                TransactionDate = reversal.ReversalDate,
                Description = description,
                Reference = $"LR-{reversal.Id:N}".ToUpperInvariant(),
                CurrencyCode = account.CurrencyCode,
                Status = JournalVoucherStatus.Posted,
                CreatedById = actor.UserId.Value,
                Lines = lines
            };
            var posting = new JournalPosting
            {
                Id = postingId,
                OrganizationId = application.OrganizationId,
                BranchId = account.BranchId,
                JournalVoucherId = voucherId,
                PostingDate = reversal.ReversalDate,
                PostedAt = DateTimeOffset.UtcNow,
                PostedById = actor.UserId.Value,
                IdempotencyKey = reversal.IdempotencyKey,
                Entries = lines.Select(line => new JournalLedgerEntry
                {
                    OrganizationId = application.OrganizationId,
                    BranchId = account.BranchId,
                    JournalPostingId = postingId,
                    JournalVoucherLineId = line.Id,
                    ChartOfAccountId = line.ChartOfAccountId,
                    Side = line.Side,
                    Amount = line.Amount,
                    Description = line.Description
                }).ToList()
            };
            voucher.Posting = posting;
            reversal.JournalPostingId = postingId;
            var subledgerEntry = account.ReverseConfirmedRepayment(
                entry,
                reversal,
                posting.Id,
                actor.UserId.Value,
                posting.PostedAt);
            db.JournalVouchers.Add(voucher);
            db.LoanAccountSubledgerEntries.Add(subledgerEntry);
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            return Ok(await ToResponseAsync(application, cancellationToken));
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(exception.Message);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The repayment reversal changed concurrently. Reload and try again.");
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation
            })
        {
            return Conflict("This repayment reversal or journal posting already exists.");
        }
        catch (Exception exception) when (IsSerializationFailure(exception))
        {
            return Conflict("The repayment changed concurrently. Refresh and try again.");
        }
    }

    [HttpPost("{id:guid}/charge-reversals")]
    [Authorize(Policy = PermissionCodes.LoanApplicationChargeReversalRequest)]
    public async Task<ActionResult<LoanApplicationResponse>> RecordChargeReversal(
        Guid id,
        LoanChargeReversalRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (request.RepaymentInstallmentId == Guid.Empty ||
            request.IdempotencyKey == Guid.Empty ||
            request.ReversalDate == default ||
            string.IsNullOrWhiteSpace(request.Reason) ||
            request.Reason.Trim().Length > 1000)
        {
            return BadRequest("Charge reversal installment, key, date, and reason are required.");
        }
        var application = await LoadApplicationForDisbursement(id, cancellationToken);
        if (application is null) return NotFound();
        try
        {
            application.RecordChargeReversal(
                request.RepaymentInstallmentId,
                request.IdempotencyKey,
                request.ReversalDate,
                actor.UserId.Value,
                DateTimeOffset.UtcNow,
                request.Reason);
            await db.SaveChangesAsync(cancellationToken);
            return Ok(await ToResponseAsync(application, cancellationToken));
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(exception.Message);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The loan changed while the charge reversal was being recorded.");
        }
    }

    [HttpPost("{id:guid}/charge-reversals/{reversalId:guid}/approve")]
    [Authorize(Policy = PermissionCodes.LoanApplicationApproveChargeReversal)]
    public async Task<ActionResult<LoanApplicationResponse>> ApproveChargeReversal(
        Guid id,
        Guid reversalId,
        LoanChargeReversalApprovalRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.ApprovalNotes) ||
            request.ApprovalNotes.Trim().Length > 1000)
        {
            return BadRequest("Charge reversal approval notes are required.");
        }

        await using var transaction = await BeginSerializableTransactionAsync(cancellationToken);
        try
        {
            var application = await LoadApplicationForDisbursement(id, cancellationToken);
            if (application is null) return NotFound();
            var account = application.LoanAccount;
            var reversal = application.ChargeReversals.SingleOrDefault(x => x.Id == reversalId);
            var installment = application.RepaymentSchedule?.Installments
                .SingleOrDefault(x => x.Id == reversal?.RepaymentInstallmentId);
            if (account is null || reversal is null || installment is null)
            {
                return NotFound("The loan account, charge, or reversal was not found.");
            }
            if (!await db.AccountingPeriods.AnyAsync(
                    period => !period.IsClosed &&
                              period.StartDate <= reversal.ReversalDate &&
                              period.EndDate >= reversal.ReversalDate,
                    cancellationToken))
            {
                return Conflict("The charge reversal date must fall within an open accounting period.");
            }
            if (!account.LoanReceivableAccountId.HasValue ||
                !account.LateFeeIncomeAccountId.HasValue)
            {
                return Conflict("The loan requires receivable and late-fee income accounts.");
            }
            var receivable = await db.ChartOfAccounts.SingleOrDefaultAsync(
                x => x.Id == account.LoanReceivableAccountId.Value &&
                     x.AccountType == ChartAccountType.Asset &&
                     x.IsActive &&
                     x.AllowDirectPosting,
                cancellationToken);
            var lateFeeIncome = await db.ChartOfAccounts.SingleOrDefaultAsync(
                x => x.Id == account.LateFeeIncomeAccountId.Value &&
                     x.AccountType == ChartAccountType.Income &&
                     x.IsActive &&
                     x.AllowDirectPosting,
                cancellationToken);
            if (receivable is null || lateFeeIncome is null)
            {
                return Conflict("The receivable and late-fee income accounts must be active posting-enabled accounts.");
            }

            application.ApproveChargeReversal(
                reversalId,
                actor.UserId.Value,
                DateTimeOffset.UtcNow,
                request.ApprovalNotes);

            var voucherId = Guid.NewGuid();
            var postingId = Guid.NewGuid();
            var description = $"Loan late-fee reversal {application.ApplicationNumber}";
            var lines = new[]
            {
                new JournalVoucherLine
                {
                    Id = Guid.NewGuid(),
                    OrganizationId = application.OrganizationId,
                    JournalVoucherId = voucherId,
                    ChartOfAccountId = lateFeeIncome.Id,
                    Side = JournalEntrySide.Debit,
                    Amount = reversal.Amount,
                    Description = description
                },
                new JournalVoucherLine
                {
                    Id = Guid.NewGuid(),
                    OrganizationId = application.OrganizationId,
                    JournalVoucherId = voucherId,
                    ChartOfAccountId = receivable.Id,
                    Side = JournalEntrySide.Credit,
                    Amount = reversal.Amount,
                    Description = description
                }
            };
            var voucher = new JournalVoucher
            {
                Id = voucherId,
                OrganizationId = application.OrganizationId,
                BranchId = account.BranchId,
                TransactionDate = reversal.ReversalDate,
                Description = description,
                Reference = $"LCR-{reversal.Id:N}".ToUpperInvariant(),
                CurrencyCode = account.CurrencyCode,
                Status = JournalVoucherStatus.Posted,
                CreatedById = actor.UserId.Value,
                Lines = lines
            };
            var posting = new JournalPosting
            {
                Id = postingId,
                OrganizationId = application.OrganizationId,
                BranchId = account.BranchId,
                JournalVoucherId = voucherId,
                PostingDate = reversal.ReversalDate,
                PostedAt = DateTimeOffset.UtcNow,
                PostedById = actor.UserId.Value,
                IdempotencyKey = reversal.IdempotencyKey,
                Entries = lines.Select(line => new JournalLedgerEntry
                {
                    OrganizationId = application.OrganizationId,
                    BranchId = account.BranchId,
                    JournalPostingId = postingId,
                    JournalVoucherLineId = line.Id,
                    ChartOfAccountId = line.ChartOfAccountId,
                    Side = line.Side,
                    Amount = line.Amount,
                    Description = line.Description
                }).ToList()
            };
            voucher.Posting = posting;
            reversal.JournalPostingId = postingId;
            var subledgerEntry = account.ReverseLateFee(
                installment,
                reversal.IdempotencyKey,
                postingId,
                actor.UserId.Value,
                posting.PostedAt,
                reversal.Reason);
            db.JournalVouchers.Add(voucher);
            db.LoanAccountSubledgerEntries.Add(subledgerEntry);
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            return Ok(await ToResponseAsync(application, cancellationToken));
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(exception.Message);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The charge reversal changed concurrently. Reload and try again.");
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation
            })
        {
            return Conflict("This charge reversal or journal posting already exists.");
        }
        catch (Exception exception) when (IsSerializationFailure(exception))
        {
            return Conflict("The charge reversal changed concurrently. Refresh and try again.");
        }
    }

    [HttpPost("{id:guid}/restructuring-requests")]
    [Authorize(Policy = PermissionCodes.LoanApplicationRestructuringRequestAccess)]
    public async Task<ActionResult<LoanApplicationResponse>> RecordRestructuringRequest(
        Guid id,
        LoanApplicationRestructuringRequestRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (request.IdempotencyKey == Guid.Empty)
        {
            return BadRequest("A unique restructuring request key is required.");
        }
        if (string.IsNullOrWhiteSpace(request.RequestNotes) || request.RequestNotes.Trim().Length > 1000)
        {
            return BadRequest("Restructuring request notes are required and cannot exceed 1000 characters.");
        }

        var application = await db.LoanApplications.AsSplitQuery()
            .Include(x => x.EligibilityAssessments)
            .Include(x => x.LoanProductPolicyVersion)
            .Include(x => x.Approvals)
            .Include(x => x.Sanction)
            .Include(x => x.DisbursementRecord)
            .Include(x => x.LoanAccount)
                .ThenInclude(account => account!.SubledgerEntries)
            .Include(x => x.DisbursementRequests)
            .Include(x => x.RepaymentSchedule)
                .ThenInclude(x => x!.Installments)
                    .ThenInclude(x => x.RepaymentEntries)
                        .ThenInclude(x => x.ReceiptConfirmation)
            .Include(x => x.RestructuringRequests)
                .ThenInclude(x => x.Assessment)
            .Include(x => x.RepaymentReversals)
            .Include(x => x.ChargeReversals)
            .Include(x => x.LoanAccount)
                .ThenInclude(account => account!.LifecycleActions)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (application is null) return NotFound();

        try
        {
            application.RecordRestructuringRequest(
                request.IdempotencyKey,
                actor.UserId.Value,
                DateTimeOffset.UtcNow,
                request.RequestNotes);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(exception.Message);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The application changed while the restructuring request was being recorded. Reload and try again.");
        }

        return Ok(await ToResponseAsync(application, cancellationToken));
    }

    [HttpPost("{id:guid}/restructuring-requests/{requestId:guid}/assessments")]
    [Authorize(Policy = PermissionCodes.LoanApplicationRestructuringAssessmentAccess)]
    public async Task<ActionResult<LoanApplicationResponse>> AssessRestructuringRequest(
        Guid id,
        Guid requestId,
        LoanApplicationRestructuringAssessmentRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.AssessmentNotes) || request.AssessmentNotes.Trim().Length > 1000)
        {
            return BadRequest("Restructuring assessment notes are required and cannot exceed 1000 characters.");
        }

        var application = await db.LoanApplications.AsSplitQuery()
            .Include(x => x.EligibilityAssessments)
            .Include(x => x.LoanProductPolicyVersion)
            .Include(x => x.Approvals)
            .Include(x => x.Sanction)
            .Include(x => x.DisbursementRecord)
            .Include(x => x.LoanAccount)
                .ThenInclude(account => account!.SubledgerEntries)
            .Include(x => x.DisbursementRequests)
            .Include(x => x.RepaymentSchedule)
                .ThenInclude(x => x!.Installments)
                    .ThenInclude(x => x.RepaymentEntries)
                        .ThenInclude(x => x.ReceiptConfirmation)
            .Include(x => x.RestructuringRequests)
                .ThenInclude(x => x.Assessment)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (application is null) return NotFound();

        try
        {
            application.AssessRestructuringRequest(
                requestId,
                actor.UserId.Value,
                DateTimeOffset.UtcNow,
                request.AssessmentNotes);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(exception.Message);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The application changed while the restructuring request was being assessed. Reload and try again.");
        }

        return Ok(await ToResponseAsync(application, cancellationToken));
    }

    [HttpPost("{id:guid}/restructuring-requests/{requestId:guid}/approve")]
    [Authorize(Policy = PermissionCodes.LoanApplicationRestructuringApprovalAccess)]
    public async Task<ActionResult<LoanApplicationResponse>> ApproveRestructuringRequest(
        Guid id,
        Guid requestId,
        LoanApplicationRestructuringApprovalRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (request.ReplacementPrincipalAmount <= 0 ||
            request.ReplacementTermMonths <= 0 ||
            request.EffectiveDate == default ||
            string.IsNullOrWhiteSpace(request.ApprovalNotes) ||
            request.ApprovalNotes.Trim().Length > 1000)
        {
            return BadRequest("Replacement principal, positive term, effective date, and approval notes are required.");
        }

        await using var transaction = await BeginSerializableTransactionAsync(cancellationToken);
        try
        {
            var application = await LoadApplicationForDisbursement(id, cancellationToken);
            if (application is null) return NotFound();
            application.ApproveRestructuringRequest(
                requestId,
                request.ReplacementPrincipalAmount,
                request.ReplacementTermMonths,
                request.EffectiveDate,
                actor.UserId.Value,
                DateTimeOffset.UtcNow,
                request.ApprovalNotes);
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            return Ok(await ToResponseAsync(application, cancellationToken));
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(exception.Message);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The restructuring request changed while it was being approved. Reload and try again.");
        }
        catch (Exception exception) when (IsSerializationFailure(exception))
        {
            return Conflict("The restructuring request changed concurrently. Refresh and try again.");
        }
    }

    [HttpPost("{id:guid}/lifecycle-actions")]
    [Authorize(Policy = PermissionCodes.LoanApplicationLifecycleRequest)]
    public async Task<ActionResult<LoanApplicationResponse>> RecordLifecycleAction(
        Guid id,
        LoanAccountLifecycleActionRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (request.IdempotencyKey == Guid.Empty ||
            request.Amount <= 0 ||
            request.EffectiveDate == default ||
            string.IsNullOrWhiteSpace(request.Notes) ||
            request.Notes.Trim().Length > 1000)
        {
            return BadRequest("A lifecycle key, positive amount, effective date, and notes are required.");
        }

        var application = await LoadApplicationForDisbursement(id, cancellationToken);
        if (application is null) return NotFound();
        try
        {
            application.RecordLifecycleAction(
                request.Type,
                request.Amount,
                request.EffectiveDate,
                request.FundingAccountId,
                request.IdempotencyKey,
                actor.UserId.Value,
                DateTimeOffset.UtcNow,
                request.Notes);
            await db.SaveChangesAsync(cancellationToken);
            return Ok(await ToResponseAsync(application, cancellationToken));
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(exception.Message);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The loan changed while the lifecycle action was being recorded.");
        }
    }

    [HttpPost("{id:guid}/lifecycle-actions/{actionId:guid}/approve")]
    [Authorize(Policy = PermissionCodes.LoanApplicationApproveLifecycleAction)]
    public async Task<ActionResult<LoanApplicationResponse>> ApproveLifecycleAction(
        Guid id,
        Guid actionId,
        LoanAccountLifecycleActionApprovalRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.ApprovalNotes) ||
            request.ApprovalNotes.Trim().Length > 1000)
        {
            return BadRequest("Lifecycle approval notes are required.");
        }

        await using var transaction = await BeginSerializableTransactionAsync(cancellationToken);
        try
        {
            var application = await LoadApplicationForDisbursement(id, cancellationToken);
            if (application is null) return NotFound();
            var account = application.LoanAccount;
            var action = application.LifecycleActions.SingleOrDefault(x => x.Id == actionId);
            if (account is null || action is null)
            {
                return NotFound("The loan account or lifecycle action was not found.");
            }
            if (!await db.AccountingPeriods.AnyAsync(
                    period => !period.IsClosed &&
                              period.StartDate <= action.EffectiveDate &&
                              period.EndDate >= action.EffectiveDate,
                    cancellationToken))
            {
                return Conflict("The lifecycle effective date must fall within an open accounting period.");
            }
            if (!account.LoanReceivableAccountId.HasValue)
            {
                return Conflict("The loan receivable account is required.");
            }

            Guid postingAccountId;
            if (action.Type == LoanAccountLifecycleActionType.WriteOff)
            {
                if (!account.WriteOffExpenseAccountId.HasValue)
                {
                    return Conflict("The write-off expense account is required.");
                }
                postingAccountId = account.WriteOffExpenseAccountId.Value;
            }
            else
            {
                if (!action.FundingAccountId.HasValue)
                {
                    return Conflict("A funding account is required.");
                }
                postingAccountId = action.FundingAccountId.Value;
            }
            var postingAccount = await db.ChartOfAccounts.SingleOrDefaultAsync(
                account => account.Id == postingAccountId &&
                           account.IsActive &&
                           account.AllowDirectPosting,
                cancellationToken);
            var receivableAccount = await db.ChartOfAccounts.SingleOrDefaultAsync(
                receivable => receivable.Id == account.LoanReceivableAccountId!.Value &&
                              receivable.AccountType == ChartAccountType.Asset &&
                              receivable.IsActive &&
                              receivable.AllowDirectPosting,
                cancellationToken);
            if (postingAccount is null || receivableAccount is null)
            {
                return Conflict("The lifecycle posting accounts must be active and posting-enabled.");
            }

            application.ApproveLifecycleAction(
                actionId,
                actor.UserId.Value,
                DateTimeOffset.UtcNow,
                request.ApprovalNotes);

            var voucherId = Guid.NewGuid();
            var postingId = Guid.NewGuid();
            var debitAccountId = action.Type == LoanAccountLifecycleActionType.WriteOff
                ? account.WriteOffExpenseAccountId!.Value
                : action.FundingAccountId!.Value;
            var description = $"Loan {action.Type} {application.ApplicationNumber}";
            var creditAmount = action.Type == LoanAccountLifecycleActionType.Settlement
                ? account.TotalOutstanding
                : action.Amount;
            var lines = new List<JournalVoucherLine>
            {
                new JournalVoucherLine
                {
                    Id = Guid.NewGuid(),
                    OrganizationId = application.OrganizationId,
                    JournalVoucherId = voucherId,
                    ChartOfAccountId = debitAccountId,
                    Side = JournalEntrySide.Debit,
                    Amount = action.Amount,
                    Description = description
                }
            };
            if (action.Type == LoanAccountLifecycleActionType.Settlement &&
                action.WaivedAmount > 0)
            {
                if (!account.WriteOffExpenseAccountId.HasValue)
                {
                    return Conflict("The write-off expense account is required for settlement waivers.");
                }
                lines.Add(new JournalVoucherLine
                {
                    Id = Guid.NewGuid(),
                    OrganizationId = application.OrganizationId,
                    JournalVoucherId = voucherId,
                    ChartOfAccountId = account.WriteOffExpenseAccountId.Value,
                    Side = JournalEntrySide.Debit,
                    Amount = action.WaivedAmount,
                    Description = $"{description} - waived balance"
                });
            }
            lines.Add(
                new JournalVoucherLine
                {
                    Id = Guid.NewGuid(),
                    OrganizationId = application.OrganizationId,
                    JournalVoucherId = voucherId,
                    ChartOfAccountId = account.LoanReceivableAccountId.Value,
                    Side = JournalEntrySide.Credit,
                    Amount = creditAmount,
                    Description = description
                });
            var voucher = new JournalVoucher
            {
                Id = voucherId,
                OrganizationId = application.OrganizationId,
                BranchId = account.BranchId,
                TransactionDate = action.EffectiveDate,
                Description = description,
                Reference = $"LN-{action.Id:N}".ToUpperInvariant(),
                CurrencyCode = account.CurrencyCode,
                Status = JournalVoucherStatus.Posted,
                CreatedById = actor.UserId.Value,
                Lines = lines
            };
            var posting = new JournalPosting
            {
                Id = postingId,
                OrganizationId = application.OrganizationId,
                BranchId = account.BranchId,
                JournalVoucherId = voucherId,
                PostingDate = action.EffectiveDate,
                PostedAt = DateTimeOffset.UtcNow,
                PostedById = actor.UserId.Value,
                IdempotencyKey = action.IdempotencyKey,
                Entries = lines.Select(line => new JournalLedgerEntry
                {
                    OrganizationId = application.OrganizationId,
                    BranchId = account.BranchId,
                    JournalPostingId = postingId,
                    JournalVoucherLineId = line.Id,
                    ChartOfAccountId = line.ChartOfAccountId,
                    Side = line.Side,
                    Amount = line.Amount,
                    Description = line.Description
                }).ToList()
            };
            voucher.Posting = posting;
            var subledgerEntry = account.ApplyLifecycleAction(
                action,
                posting.Id,
                actor.UserId.Value,
                posting.PostedAt);
            db.JournalVouchers.Add(voucher);
            db.LoanAccountSubledgerEntries.Add(subledgerEntry);
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            return Ok(await ToResponseAsync(application, cancellationToken));
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(exception.Message);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation
            })
        {
            return Conflict("This lifecycle action has already been posted.");
        }
        catch (Exception exception) when (IsSerializationFailure(exception))
        {
            return Conflict("The loan changed concurrently. Refresh and try again.");
        }
    }

    [HttpPost("{id:guid}/lifecycle-actions/{actionId:guid}/reject")]
    [Authorize(Policy = PermissionCodes.LoanApplicationApproveLifecycleAction)]
    public async Task<ActionResult<LoanApplicationResponse>> RejectLifecycleAction(
        Guid id,
        Guid actionId,
        LoanAccountLifecycleActionRejectionRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.RejectionReason) ||
            request.RejectionReason.Trim().Length > 1000)
        {
            return BadRequest("Lifecycle action rejection reason is required.");
        }

        var application = await LoadApplicationForDisbursement(id, cancellationToken);
        if (application is null) return NotFound();
        try
        {
            application.RejectLifecycleAction(
                actionId,
                actor.UserId.Value,
                DateTimeOffset.UtcNow,
                request.RejectionReason);
            await db.SaveChangesAsync(cancellationToken);
            return Ok(await ToResponseAsync(application, cancellationToken));
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(exception.Message);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The lifecycle action changed while it was being rejected.");
        }
    }

    [HttpPost("{id:guid}/submit")]
    [Authorize(Policy = PermissionCodes.LoanApplicationSubmitAccess)]
    public async Task<ActionResult<LoanApplicationResponse>> Submit(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();

        var application = await db.LoanApplications
            .Include(x => x.LoanProductPolicyVersion)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (application is null) return NotFound();
        if (!application.LoanProductPolicyVersionId.HasValue)
        {
            return Conflict("Update this draft to capture its loan product policy before submitting it.");
        }

        var product = await db.LoanProducts.SingleOrDefaultAsync(
            x => x.Id == application.LoanProductId,
            cancellationToken);
        if (product is null) return NotFound("Loan product was not found in the active organization.");
        if (!product.IsActive) return Conflict("The selected loan product is inactive.");

        try
        {
            application.Submit(actor.UserId.Value, DateTimeOffset.UtcNow);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(exception.Message);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The draft was changed or submitted by another user. Reload the application.");
        }

        return Ok(await ToResponseAsync(application, cancellationToken));
    }

    [HttpPost("{id:guid}/eligibility-assessments")]
    [Authorize(Policy = PermissionCodes.LoanApplicationAssessmentAccess)]
    public async Task<ActionResult<LoanApplicationResponse>> AssessEligibility(
        Guid id,
        LoanEligibilityAssessmentRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (request.Decision is not { } decision || !Enum.IsDefined(decision))
        {
            return BadRequest("Select a valid eligibility decision.");
        }
        if (string.IsNullOrWhiteSpace(request.Notes) || request.Notes.Trim().Length > 1000)
        {
            return BadRequest("Assessment notes are required and cannot exceed 1000 characters.");
        }

        var application = await db.LoanApplications
            .AsSplitQuery()
            .Include(x => x.EligibilityAssessments)
            .Include(x => x.LoanProductPolicyVersion)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (application is null) return NotFound();

        var expectedRevision = application.Revision;
        try
        {
            var assessment = application.AssessEligibility(
                decision,
                actor.UserId.Value,
                DateTimeOffset.UtcNow,
                request.Notes);
            db.LoanEligibilityAssessments.Add(assessment);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(exception.Message);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            var databaseValues = await db.Entry(application).GetDatabaseValuesAsync(cancellationToken);
            var databaseRevision = databaseValues?.GetValue<int>(nameof(LoanApplication.Revision));
            var databaseStatus = databaseValues?.GetValue<LoanApplicationStatus>(nameof(LoanApplication.Status));
            var conflictingEntities = string.Join(
                ", ",
                exception.Entries.Select(entry => entry.Metadata.ClrType.Name));
            logger.LogWarning(
                exception,
                "Could not save eligibility assessment for application {ApplicationId} in organization {OrganizationId} by reviewer {ReviewerId}. Expected revision {ExpectedRevision}; database revision {DatabaseRevision}; database status {DatabaseStatus}; conflicting entities: {ConflictingEntities}.",
                id,
                organization.OrganizationId,
                actor.UserId,
                expectedRevision,
                databaseRevision,
                databaseStatus,
                conflictingEntities);
            return Conflict("The application changed while the assessment was being saved. No assessment was recorded. Reload and retry.");
        }

        return Ok(await ToResponseAsync(application, cancellationToken));
    }

    [HttpPost("{id:guid}/approval-decisions")]
    [Authorize(Policy = PermissionCodes.LoanApplicationApprovalAccess)]
    public async Task<ActionResult<LoanApplicationResponse>> RecordApprovalDecision(
        Guid id,
        LoanApplicationApprovalRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (request.Decision is not { } decision || !Enum.IsDefined(decision))
        {
            return BadRequest("Select a valid approval decision.");
        }
        if (string.IsNullOrWhiteSpace(request.Notes) || request.Notes.Trim().Length > 1000)
        {
            return BadRequest("Approval notes are required and cannot exceed 1000 characters.");
        }

        var application = await db.LoanApplications.AsSplitQuery()
            .Include(x => x.EligibilityAssessments)
            .Include(x => x.LoanProductPolicyVersion)
            .Include(x => x.Approvals)
            .Include(x => x.Guarantors)
            .Include(x => x.Collateral)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (application is null) return NotFound();

        try
        {
            var approval = application.RecordApprovalDecision(
                decision,
                actor.UserId.Value,
                DateTimeOffset.UtcNow,
                request.Notes);
            db.LoanApplicationApprovals.Add(approval);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(exception.Message);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The application decision changed concurrently. Reload the application.");
        }

        return Ok(await ToResponseAsync(application, cancellationToken));
    }

    [HttpPost("{id:guid}/guarantors")]
    [Authorize(Policy = PermissionCodes.LoanApplicationSecurityCaptureAccess)]
    public async Task<ActionResult<LoanApplicationResponse>> AddGuarantor(
        Guid id,
        LoanApplicationGuarantorRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (!await db.Customers.AnyAsync(x => x.Id == request.GuarantorCustomerId, cancellationToken))
        {
            return NotFound("Guarantor customer was not found in the active organization.");
        }

        var application = await LoadSecurityCaptureApplication(id, cancellationToken);
        if (application is null) return NotFound();

        try
        {
            var guarantor = application.AddGuarantor(
                request.GuarantorCustomerId,
                request.Relationship,
                request.Notes);
            db.LoanApplicationGuarantors.Add(guarantor);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(exception.Message);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The application changed while the guarantor was being recorded. Reload and try again.");
        }

        return Ok(await ToResponseAsync(application, cancellationToken));
    }

    [HttpGet("{id:guid}/collateral-options")]
    [Authorize(Policy = PermissionCodes.LoanApplicationSecurityCaptureAccess)]
    public async Task<ActionResult<LoanApplicationCollateralOptionsResponse>> GetCollateralOptions(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        var application = await db.LoanApplications
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (application is null) return NotFound();

        return Ok(await GetCollateralOptionsAsync(application, cancellationToken));
    }

    [HttpPost("{id:guid}/collateral")]
    [Authorize(Policy = PermissionCodes.LoanApplicationSecurityCaptureAccess)]
    public async Task<ActionResult<LoanApplicationResponse>> AddCollateral(
        Guid id,
        LoanApplicationCollateralRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (!Enum.IsDefined(request.Source)) return BadRequest("Select a valid collateral source.");
        if (request.Source == LoanApplicationCollateralSource.Other &&
            (request.ShareAccountId.HasValue || request.DepositAccountId.HasValue || request.PledgedAmount.HasValue))
        {
            return BadRequest("Manual collateral cannot include account or pledged amount fields.");
        }
        if (request.Source != LoanApplicationCollateralSource.Other &&
            (!request.PledgedAmount.HasValue || !IsValidAmount(request.PledgedAmount.Value)))
        {
            return BadRequest("Enter a positive pledged amount with at most four decimal places.");
        }
        if (request.Source == LoanApplicationCollateralSource.ShareAccount &&
            (!request.ShareAccountId.HasValue || request.DepositAccountId.HasValue))
        {
            return BadRequest("Select exactly one share account.");
        }
        if (request.Source == LoanApplicationCollateralSource.DepositAccount &&
            (!request.DepositAccountId.HasValue || request.ShareAccountId.HasValue))
        {
            return BadRequest("Select exactly one deposit account.");
        }
        if (request.Source == LoanApplicationCollateralSource.Other &&
            request.OwnerCustomerId == Guid.Empty)
        {
            return BadRequest("Select a valid collateral owner.");
        }

        await using var transaction = await BeginSerializableTransactionAsync(cancellationToken);
        try
        {
            var application = await LoadSecurityCaptureApplication(id, cancellationToken);
            if (application is null) return NotFound();

            LoanApplicationCollateral collateral;
            if (request.Source == LoanApplicationCollateralSource.Other)
            {
                if (request.OwnerCustomerId.HasValue &&
                    !await db.Customers.AnyAsync(x => x.Id == request.OwnerCustomerId.Value, cancellationToken))
                {
                    return NotFound("Collateral owner customer was not found in the active organization.");
                }

                collateral = application.AddCollateral(
                    request.Type,
                    request.Description,
                    request.OwnerCustomerId,
                    request.Notes);
            }
            else
            {
                if (request.OwnerCustomerId.HasValue && request.OwnerCustomerId != application.CustomerId)
                {
                    return BadRequest("Account-backed collateral must be owned by the loan applicant.");
                }

                var selectedAccount =
                    await GetSelectedCollateralAccountAsync(application, request, cancellationToken);
                if (selectedAccount is null) return NotFound("The selected collateral account was not found for the loan applicant.");
                if (!string.Equals(selectedAccount.CurrencyCode, application.CurrencyCode, StringComparison.Ordinal))
                {
                    return Conflict("The collateral account currency must match the loan application currency.");
                }
                if (request.PledgedAmount!.Value > selectedAccount.AvailableAmount)
                {
                    return Conflict("The pledged amount exceeds the account value available after existing holds and withdrawals.");
                }

                var accountId = request.Source == LoanApplicationCollateralSource.ShareAccount
                    ? request.ShareAccountId!.Value
                    : request.DepositAccountId!.Value;
                collateral = application.AddAccountCollateral(
                    request.Source,
                    accountId,
                    request.PledgedAmount.Value,
                    selectedAccount.CurrencyCode,
                    selectedAccount.AccountReference,
                    request.Notes);
            }

            db.LoanApplicationCollateral.Add(collateral);
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            return Ok(await ToResponseAsync(application, cancellationToken));
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(exception.Message);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The application or collateral account changed while the hold was being recorded. Reload and retry.");
        }
        catch (Exception exception) when (IsSerializationFailure(exception))
        {
            return Conflict("The collateral account balance changed concurrently. Refresh the available amount and retry.");
        }
    }

    [HttpPost("{id:guid}/collateral/{collateralId:guid}/release")]
    [Authorize(Policy = PermissionCodes.LoanApplicationSecurityCaptureAccess)]
    public async Task<ActionResult<LoanApplicationResponse>> ReleaseCollateral(
        Guid id,
        Guid collateralId,
        ReleaseLoanApplicationCollateralRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.Notes) || request.Notes.Trim().Length > 1000)
        {
            return BadRequest("Release notes are required and cannot exceed 1000 characters.");
        }

        await using var transaction = await BeginSerializableTransactionAsync(cancellationToken);
        try
        {
            var application = await db.LoanApplications
                .Include(x => x.Collateral)
                .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (application is null) return NotFound();

            application.ReleaseCollateral(
                collateralId,
                actor.UserId.Value,
                DateTimeOffset.UtcNow,
                request.Notes);
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            return Ok(await ToResponseAsync(application, cancellationToken));
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(exception.Message);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The collateral hold changed while it was being released. Reload and retry.");
        }
        catch (Exception exception) when (IsSerializationFailure(exception))
        {
            return Conflict("The collateral hold changed concurrently. Reload and retry.");
        }
    }

    [HttpPost("{id:guid}/sanctions")]
    [Authorize(Policy = PermissionCodes.LoanApplicationSanctionAccess)]
    public async Task<ActionResult<LoanApplicationResponse>> RecordSanction(
        Guid id,
        LoanApplicationSanctionRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (!IsValidAmount(request.SanctionedAmount))
        {
            return BadRequest("Sanctioned amount must be positive and have at most four decimal places.");
        }
        if (string.IsNullOrWhiteSpace(request.Notes) || request.Notes.Trim().Length > 1000)
        {
            return BadRequest("Sanction notes are required and cannot exceed 1000 characters.");
        }
        if (request.TermMonths <= 0)
        {
            return BadRequest("The approved term must be a positive number of months.");
        }

        var application = await db.LoanApplications.AsSplitQuery()
            .Include(x => x.EligibilityAssessments)
            .Include(x => x.Approvals)
            .Include(x => x.LoanProductPolicyVersion)
            .Include(x => x.Guarantors)
            .Include(x => x.Collateral)
            .Include(x => x.Sanction)
            .Include(x => x.DisbursementRecord)
            .Include(x => x.LoanAccount)
                .ThenInclude(account => account!.SubledgerEntries)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (application is null) return NotFound();

        try
        {
            var sanction = application.RecordSanction(
                request.SanctionedAmount,
                request.TermMonths,
                application.LoanProductPolicyVersion
                    ?? throw new InvalidOperationException("The application has no effective loan product policy version."),
                actor.UserId.Value,
                DateTimeOffset.UtcNow,
                request.Notes);
            db.LoanApplicationSanctions.Add(sanction);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(exception.Message);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The application changed while the sanction was being recorded. Reload and try again.");
        }

        return Ok(await ToResponseAsync(application, cancellationToken));
    }

    private async Task<LoanApplicationCollateralOptionsResponse> GetCollateralOptionsAsync(
        LoanApplication application,
        CancellationToken cancellationToken)
    {
        var shareAccounts = await db.ShareAccounts.AsNoTracking()
            .Where(account =>
                account.Member!.CustomerId == application.CustomerId &&
                account.Member.Status == MemberStatus.Active &&
                account.Member.Customer!.Status == CustomerStatus.Verified &&
                account.CurrencyCode == application.CurrencyCode)
            .Select(account => new
            {
                account.Id,
                account.AccountReference,
                account.CurrencyCode,
                ProductName = account.ShareProduct!.Name
            })
            .OrderBy(account => account.AccountReference)
            .ToListAsync(cancellationToken);
        var shareAccountIds = shareAccounts.Select(account => account.Id).ToArray();
        var shareValues = await db.SharePurchaseTransactions
            .Where(transaction =>
                shareAccountIds.Contains(transaction.ShareAccountId) &&
                transaction.Status == SharePurchaseStatus.Posted)
            .GroupBy(transaction => transaction.ShareAccountId)
            .Select(group => new { AccountId = group.Key, Value = group.Sum(transaction => transaction.Amount) })
            .ToDictionaryAsync(row => row.AccountId, row => row.Value, cancellationToken);
        var shareHolds = await db.LoanApplicationCollateral
            .Where(collateral => collateral.ShareAccountId.HasValue && collateral.ReleasedAt == null)
            .GroupBy(collateral => collateral.ShareAccountId!.Value)
            .Select(group => new
            {
                AccountId = group.Key,
                Amount = group.Sum(collateral => collateral.PledgedAmount ?? 0m)
            })
            .ToDictionaryAsync(row => row.AccountId, row => row.Amount, cancellationToken);
        var shareOptions = shareAccounts
            .Select(account =>
            {
                var currentValue = shareValues.GetValueOrDefault(account.Id);
                var pledged = shareHolds.GetValueOrDefault(account.Id);
                return new LoanCollateralAccountOptionResponse(
                    account.Id,
                    account.AccountReference,
                    account.ProductName,
                    account.CurrencyCode,
                    currentValue,
                    pledged,
                    Math.Max(0m, currentValue - pledged));
            })
            .ToList();

        var depositAccounts = await db.DepositAccounts.AsNoTracking()
            .Where(account =>
                account.CustomerId == application.CustomerId &&
                account.Status == DepositAccountStatus.Active &&
                account.Customer.Status == CustomerStatus.Verified &&
                account.CurrencyCode == application.CurrencyCode)
            .Select(account => new
            {
                account.Id,
                account.AccountReference,
                account.CurrencyCode,
                account.OpeningBalance,
                MinimumBalance = account.PolicyVersion.MinimumBalance ?? 0m,
                ProductName = account.Product.Name
            })
            .OrderBy(account => account.AccountReference)
            .ToListAsync(cancellationToken);
        var depositAccountIds = depositAccounts.Select(account => account.Id).ToArray();
        var depositBalanceChanges = await db.DepositCashTransactions
            .Where(transaction =>
                depositAccountIds.Contains(transaction.DepositAccountId) &&
                transaction.Status == DepositCashTransactionStatus.Posted)
            .GroupBy(transaction => transaction.DepositAccountId)
            .Select(group => new
            {
                AccountId = group.Key,
                BalanceChange = group.Sum(transaction =>
                    transaction.Type == DepositCashTransactionType.Deposit
                        ? transaction.Amount
                        : -transaction.Amount)
            })
            .ToDictionaryAsync(row => row.AccountId, row => row.BalanceChange, cancellationToken);
        var pendingDepositWithdrawals = await db.DepositCashTransactions
            .Where(transaction =>
                depositAccountIds.Contains(transaction.DepositAccountId) &&
                transaction.Type == DepositCashTransactionType.Withdrawal &&
                transaction.Status == DepositCashTransactionStatus.PendingApproval)
            .GroupBy(transaction => transaction.DepositAccountId)
            .Select(group => new { AccountId = group.Key, Amount = group.Sum(transaction => transaction.Amount) })
            .ToDictionaryAsync(row => row.AccountId, row => row.Amount, cancellationToken);
        var depositHolds = await db.LoanApplicationCollateral
            .Where(collateral => collateral.DepositAccountId.HasValue && collateral.ReleasedAt == null)
            .GroupBy(collateral => collateral.DepositAccountId!.Value)
            .Select(group => new
            {
                AccountId = group.Key,
                Amount = group.Sum(collateral => collateral.PledgedAmount ?? 0m)
            })
            .ToDictionaryAsync(row => row.AccountId, row => row.Amount, cancellationToken);
        var depositOptions = depositAccounts
            .Select(account =>
            {
                var currentValue = account.OpeningBalance + depositBalanceChanges.GetValueOrDefault(account.Id);
                var pledged = depositHolds.GetValueOrDefault(account.Id);
                var pendingWithdrawals = pendingDepositWithdrawals.GetValueOrDefault(account.Id);
                var available = Math.Max(
                    0m,
                    currentValue - pledged - pendingWithdrawals - account.MinimumBalance);
                return new LoanCollateralAccountOptionResponse(
                    account.Id,
                    account.AccountReference,
                    account.ProductName,
                    account.CurrencyCode,
                    currentValue,
                    pledged,
                    available);
            })
            .ToList();

        return new LoanApplicationCollateralOptionsResponse(shareOptions, depositOptions);
    }

    private async Task<SelectedCollateralAccount?> GetSelectedCollateralAccountAsync(
        LoanApplication application,
        LoanApplicationCollateralRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Source == LoanApplicationCollateralSource.ShareAccount)
        {
            var account = await db.ShareAccounts
                .Include(x => x.Member)
                    .ThenInclude(x => x!.Customer)
                .Include(x => x.ShareProduct)
                .SingleOrDefaultAsync(
                    x => x.Id == request.ShareAccountId!.Value &&
                         x.Member!.CustomerId == application.CustomerId,
                    cancellationToken);
            if (account is null) return null;
            if (account.Member!.Status != MemberStatus.Active ||
                account.Member.Customer!.Status != CustomerStatus.Verified)
            {
                throw new InvalidOperationException("The applicant must have an active share account and verified customer profile.");
            }

            var currentValue = await db.SharePurchaseTransactions
                .Where(transaction =>
                    transaction.ShareAccountId == account.Id &&
                    transaction.Status == SharePurchaseStatus.Posted)
                .SumAsync(transaction => (decimal?)transaction.Amount, cancellationToken) ?? 0m;
            var alreadyPledged = await GetActiveShareCollateralAmountAsync(account.Id, cancellationToken);
            return new SelectedCollateralAccount(
                account.CurrencyCode,
                $"{account.AccountReference} — {account.ShareProduct!.Name}",
                Math.Max(0m, currentValue - alreadyPledged));
        }

        var depositAccount = await db.DepositAccounts
            .Include(x => x.Customer)
            .Include(x => x.Product)
            .Include(x => x.PolicyVersion)
            .SingleOrDefaultAsync(
                x => x.Id == request.DepositAccountId!.Value &&
                     x.CustomerId == application.CustomerId,
                cancellationToken);
        if (depositAccount is null) return null;
        if (depositAccount.Status != DepositAccountStatus.Active ||
            depositAccount.Customer.Status != CustomerStatus.Verified)
        {
            throw new InvalidOperationException("The applicant must have an active deposit account and verified customer profile.");
        }

        var balance = await GetDepositAccountBalanceAsync(depositAccount, cancellationToken);
        var pendingWithdrawals = await GetPendingDepositWithdrawalsAsync(depositAccount.Id, cancellationToken);
        var alreadyPledgedAmount = await GetActiveDepositCollateralAmountAsync(depositAccount.Id, cancellationToken);
        var minimumBalance = depositAccount.PolicyVersion.MinimumBalance ?? 0m;
        return new SelectedCollateralAccount(
            depositAccount.CurrencyCode,
            $"{depositAccount.AccountReference} — {depositAccount.Product.Name}",
            Math.Max(0m, balance - pendingWithdrawals - alreadyPledgedAmount - minimumBalance));
    }

    private async Task<decimal> GetDepositAccountBalanceAsync(
        DepositAccount account,
        CancellationToken cancellationToken)
    {
        var balanceChange = await db.DepositCashTransactions
            .Where(transaction =>
                transaction.DepositAccountId == account.Id &&
                transaction.Status == DepositCashTransactionStatus.Posted)
            .SumAsync(
                transaction => (decimal?)(transaction.Type == DepositCashTransactionType.Deposit
                    ? transaction.Amount
                    : -transaction.Amount),
                cancellationToken) ?? 0m;
        return account.OpeningBalance + balanceChange;
    }

    private async Task<decimal> GetPendingDepositWithdrawalsAsync(
        Guid depositAccountId,
        CancellationToken cancellationToken) =>
        await db.DepositCashTransactions
            .Where(transaction =>
                transaction.DepositAccountId == depositAccountId &&
                transaction.Type == DepositCashTransactionType.Withdrawal &&
                transaction.Status == DepositCashTransactionStatus.PendingApproval)
            .SumAsync(transaction => (decimal?)transaction.Amount, cancellationToken)
            ?? 0m;

    private async Task<decimal> GetActiveShareCollateralAmountAsync(
        Guid shareAccountId,
        CancellationToken cancellationToken) =>
        await db.LoanApplicationCollateral
            .Where(collateral =>
                collateral.ShareAccountId == shareAccountId &&
                collateral.ReleasedAt == null)
            .SumAsync(collateral => (decimal?)collateral.PledgedAmount, cancellationToken)
            ?? 0m;

    private async Task<decimal> GetActiveDepositCollateralAmountAsync(
        Guid depositAccountId,
        CancellationToken cancellationToken) =>
        await db.LoanApplicationCollateral
            .Where(collateral =>
                collateral.DepositAccountId == depositAccountId &&
                collateral.ReleasedAt == null)
            .SumAsync(collateral => (decimal?)collateral.PledgedAmount, cancellationToken)
            ?? 0m;

    private sealed record SelectedCollateralAccount(
        string CurrencyCode,
        string AccountReference,
        decimal AvailableAmount);

    private Task<LoanApplication?> LoadSecurityCaptureApplication(Guid id, CancellationToken cancellationToken) =>
        db.LoanApplications
            .AsSplitQuery()
            .Include(x => x.EligibilityAssessments)
            .Include(x => x.LoanProductPolicyVersion)
            .Include(x => x.Approvals)
            .Include(x => x.Guarantors)
            .Include(x => x.Collateral)
            .Include(x => x.Sanction)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    private Task<LoanApplication?> LoadApplicationForDisbursement(
        Guid id,
        CancellationToken cancellationToken) =>
        db.LoanApplications.AsSplitQuery()
            .Include(x => x.EligibilityAssessments)
            .Include(x => x.LoanProductPolicyVersion)
            .Include(x => x.Approvals)
            .Include(x => x.Guarantors)
            .Include(x => x.Collateral)
            .Include(x => x.Sanction)
            .Include(x => x.DisbursementRequests)
            .Include(x => x.DisbursementRecord)
            .Include(x => x.LoanAccount)
                .ThenInclude(account => account!.SubledgerEntries)
            .Include(x => x.RepaymentSchedule)
                .ThenInclude(x => x!.Installments)
                    .ThenInclude(x => x.RepaymentEntries)
                        .ThenInclude(x => x.ReceiptConfirmation)
            .Include(x => x.RestructuringRequests)
                .ThenInclude(x => x.Assessment)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    private Task<bool> HasEligibleAssetAccountAsync(Guid accountId, CancellationToken cancellationToken) =>
        db.ChartOfAccounts.AnyAsync(
            account => account.Id == accountId &&
                       account.AccountType == ChartAccountType.Asset &&
                       account.IsActive &&
                       account.AllowDirectPosting,
            cancellationToken);

    private async Task<decimal> GetAvailableTellerCashAsync(
        TellerSession session,
        Guid? excludedDisbursementRequestId,
        CancellationToken cancellationToken)
    {
        var incomingTransfers = await db.TellerCashTransfers
            .Where(x => x.ToTellerSessionId == session.Id &&
                        x.Status == TellerCashTransferStatus.Accepted)
            .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;
        var acceptedOutgoingTransfers = await db.TellerCashTransfers
            .Where(x => x.FromTellerSessionId == session.Id &&
                        x.Status == TellerCashTransferStatus.Accepted)
            .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;
        var pendingOutgoingTransfers = await db.TellerCashTransfers
            .Where(x => x.FromTellerSessionId == session.Id &&
                        x.Status == TellerCashTransferStatus.Pending)
            .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;
        var postedDepositCash = await db.DepositCashTransactions
            .Where(x => x.TellerSessionId == session.Id &&
                        x.Status == DepositCashTransactionStatus.Posted)
            .SumAsync(
                x => (decimal?)(x.Type == DepositCashTransactionType.Deposit ? x.Amount : -x.Amount),
                cancellationToken) ?? 0m;
        var postedSharePurchases = await db.SharePurchaseTransactions
            .Where(x => x.TellerSessionId == session.Id &&
                        x.Status == SharePurchaseStatus.Posted)
            .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;
        var pendingWithdrawals = await db.DepositCashTransactions
            .Where(x => x.TellerSessionId == session.Id &&
                        x.Type == DepositCashTransactionType.Withdrawal &&
                        x.Status == DepositCashTransactionStatus.PendingApproval)
            .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;
        var postedLoanDisbursements = await db.LoanApplicationDisbursementRequests
            .Where(x => x.TellerSessionId == session.Id &&
                        x.Channel == LoanDisbursementChannel.TellerCash &&
                        x.Status == LoanDisbursementRequestStatus.Posted)
            .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;
        var pendingLoanDisbursements = await db.LoanApplicationDisbursementRequests
            .Where(x => x.TellerSessionId == session.Id &&
                        x.Status == LoanDisbursementRequestStatus.Pending &&
                        (!excludedDisbursementRequestId.HasValue ||
                         x.Id != excludedDisbursementRequestId.Value))
            .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;
        var confirmedTellerRepayments = await db.LoanApplicationRepaymentEntries
            .Where(x => x.TellerSessionId == session.Id &&
                        !x.IsReversed &&
                        x.Channel == LoanRepaymentChannel.TellerCash)
            .Where(x => db.LoanApplicationRepaymentReceiptConfirmations
                .Any(confirmation => confirmation.RepaymentEntryId == x.Id))
            .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;

        return session.OpeningCash +
               incomingTransfers -
               acceptedOutgoingTransfers +
               postedDepositCash +
               postedSharePurchases -
               postedLoanDisbursements
               + confirmedTellerRepayments
               - pendingOutgoingTransfers
               - pendingWithdrawals
               - pendingLoanDisbursements;
    }

    private static bool MatchesDisbursementRequest(
        LoanApplicationDisbursementRequest existing,
        LoanApplicationDisbursementRecordRequest request) =>
        existing.Amount == request.Amount &&
        existing.Channel == request.Channel &&
        existing.TellerSessionId == request.TellerSessionId &&
        (request.Channel == LoanDisbursementChannel.TellerCash ||
         (existing.FundingAccountId == request.FundingAccountId &&
          existing.BankTransferReference == NormalizeOptional(request.BankTransferReference) &&
          existing.BankTransferDate == request.BankTransferDate)) &&
        existing.Notes == request.Notes.Trim();

    private async Task<IDbContextTransaction?> BeginSerializableTransactionAsync(
        CancellationToken cancellationToken)
    {
        if (!db.Database.IsRelational()) return null;
        return await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
    }

    private static bool IsSerializationFailure(Exception exception) =>
        exception is PostgresException { SqlState: PostgresErrorCodes.SerializationFailure } ||
        exception is DbUpdateException
        {
            InnerException: PostgresException { SqlState: PostgresErrorCodes.SerializationFailure }
        };

    private async Task<IReadOnlyList<LoanApplicationResponse>> ToResponsesAsync(
        IReadOnlyCollection<LoanApplication> applications,
        CancellationToken cancellationToken)
    {
        var responses = applications.Select(ToResponse).ToList();
        var userIds = responses.SelectMany(GetUserIds).Distinct().ToArray();
        if (userIds.Length == 0) return responses;

        var userDisplayNames = await db.Users.AsNoTracking()
            .Where(user => userIds.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id, user => user.DisplayName, cancellationToken);

        return responses.Select(response => response with
        {
            UserDisplayNames = GetUserIds(response)
                .Where(userDisplayNames.ContainsKey)
                .ToDictionary(userId => userId, userId => userDisplayNames[userId])
        }).ToList();
    }

    private async Task<LoanApplicationResponse> ToResponseAsync(
        LoanApplication application,
        CancellationToken cancellationToken) =>
        (await ToResponsesAsync(new[] { application }, cancellationToken))[0];

    private static IEnumerable<Guid> GetUserIds(LoanApplicationResponse application)
    {
        var userIds = new HashSet<Guid>();
        void Add(Guid? userId)
        {
            if (userId.HasValue) userIds.Add(userId.Value);
        }

        Add(application.SubmittedByUserId);
        foreach (var assessment in application.EligibilityAssessments) Add(assessment.ReviewerUserId);
        foreach (var approval in application.ApprovalHistory) Add(approval.ApproverUserId);
        foreach (var guarantor in application.Guarantors) Add(guarantor.RecordedByUserId);
        foreach (var item in application.Collateral)
        {
            Add(item.RecordedByUserId);
            Add(item.ReleasedByUserId);
        }
        if (application.Sanction is { } sanction) Add(sanction.SanctionedByUserId);
        foreach (var request in application.DisbursementRequests)
        {
            Add(request.RequestedByUserId);
            Add(request.ResolvedByUserId);
        }
        if (application.DisbursementRecord is { } disbursementRecord)
        {
            Add(disbursementRecord.RecordedByUserId);
            Add(disbursementRecord.ApprovedByUserId);
        }
        if (application.LoanAccount is { } loanAccount)
        {
            Add(loanAccount.OpenedByUserId);
            foreach (var entry in loanAccount.SubledgerEntries) Add(entry.PostedByUserId);
            foreach (var action in loanAccount.LifecycleActions ?? [])
            {
                Add(action.RequestedByUserId);
                Add(action.ApprovedByUserId);
                Add(action.RejectedByUserId);
            }
        }
        if (application.RepaymentSchedule is { } schedule)
        {
            Add(schedule.RecordedByUserId);
            foreach (var entry in schedule.Installments.SelectMany(installment => installment.RepaymentEntries))
            {
                Add(entry.RecordedByUserId);
                Add(entry.ReversedByUserId);
                if (entry.ReceiptConfirmation is { } receipt) Add(receipt.ConfirmedByUserId);
            }
        }
        foreach (var request in application.RestructuringRequests ?? [])
        {
            Add(request.RequestedByUserId);
            Add(request.Assessment?.AssessedByUserId);
            Add(request.ApprovedByUserId);
        }
        foreach (var reversal in application.RepaymentReversals ?? [])
        {
            Add(reversal.RequestedByUserId);
            Add(reversal.ApprovedByUserId);
        }
        foreach (var reversal in application.ChargeReversals ?? [])
        {
            Add(reversal.RequestedByUserId);
            Add(reversal.ApprovedByUserId);
        }

        return userIds;
    }

    private static LoanApplicationResponse ToResponse(LoanApplication application) => new(
        application.Id,
        application.CustomerId,
        application.LoanProductId,
        application.LoanProductPolicyVersionId,
        application.ApplicationNumber,
        application.RequestedAmount,
        application.CurrencyCode,
        application.Purpose,
        application.Status,
        application.SubmittedAt,
        application.SubmittedByUserId,
        application.Revision,
        application.EligibilityAssessments
            .OrderBy(x => x.AssessedAt)
            .Select(x => new LoanEligibilityAssessmentResponse(
                x.Id,
                x.Decision,
                x.ReviewerUserId,
                x.AssessedAt,
                x.Notes))
            .ToList(),
        application.Approvals
            .OrderBy(x => x.DecidedAt)
            .Select(x => new LoanApplicationApprovalResponse(
                x.Id,
                x.Decision,
                x.ApproverUserId,
                x.DecidedAt,
                x.Notes))
            .ToList(),
        application.Guarantors
            .OrderBy(x => x.CreatedAt)
            .Select(x => new LoanApplicationGuarantorResponse(
                x.Id,
                x.GuarantorCustomerId,
                x.Relationship,
                x.Notes,
                x.CreatedById,
                x.CreatedAt))
            .ToList(),
        application.Collateral
            .OrderBy(x => x.CreatedAt)
            .Select(x => new LoanApplicationCollateralResponse(
                x.Id,
                x.OwnerCustomerId,
                x.Type,
                x.Description,
                x.Notes,
                x.CreatedById,
                x.CreatedAt,
                x.Source,
                x.ShareAccountId,
                x.DepositAccountId,
                x.PledgedAmount,
                x.PledgedCurrencyCode,
                x.ReleasedAt,
                x.ReleasedByUserId,
                x.ReleaseNotes))
            .ToList(),
        application.Sanction is null
            ? null
            : new LoanApplicationSanctionResponse(
                application.Sanction.Id,
                application.Sanction.SanctionedAmount,
                application.Sanction.TermMonths,
                application.Sanction.CurrencyCode,
                application.Sanction.SanctionedByUserId,
                application.Sanction.SanctionedAt,
                application.Sanction.Notes),
        application.DisbursementRequests
            .OrderBy(x => x.RequestedAt)
            .Select(request => new LoanApplicationDisbursementRequestResponse(
                request.Id,
                request.IdempotencyKey,
                request.Amount,
                request.CurrencyCode,
                request.Channel,
                request.LoanReceivableAccountId,
                request.FundingAccountId,
                request.TellerSessionId,
                request.BankTransferReference,
                request.BankTransferDate,
                request.Notes,
                request.RequestedByUserId,
                request.RequestedAt,
                request.Status,
                request.ResolvedAt,
                request.ResolvedByUserId,
                request.RejectionReason,
                request.JournalPostingId))
            .ToList(),
        application.DisbursementRecord is null
            ? null
            : new LoanApplicationDisbursementRecordResponse(
                application.DisbursementRecord.Id,
                application.DisbursementRecord.Amount,
                application.DisbursementRecord.CurrencyCode,
                application.DisbursementRecord.DisbursementRequestId,
                application.DisbursementRecord.Channel,
                application.DisbursementRecord.LoanReceivableAccountId,
                application.DisbursementRecord.FundingAccountId,
                application.DisbursementRecord.TellerSessionId,
                application.DisbursementRecord.BankTransferReference,
                application.DisbursementRecord.TransactionDate,
                application.DisbursementRecord.RecordedByUserId,
                application.DisbursementRecord.RecordedAt,
                application.DisbursementRecord.ApprovedByUserId,
                application.DisbursementRecord.ApprovedAt,
                application.DisbursementRecord.JournalPostingId,
                application.DisbursementRecord.Notes),
        application.RepaymentSchedule is null
            ? null
            : new LoanApplicationRepaymentScheduleResponse(
                application.RepaymentSchedule.Id,
                application.RepaymentSchedule.TotalPrincipal,
                application.RepaymentSchedule.CurrencyCode,
                application.RepaymentSchedule.RecordedByUserId,
                application.RepaymentSchedule.RecordedAt,
                application.RepaymentSchedule.Notes,
                application.RepaymentSchedule.Installments
                    .OrderBy(x => x.InstallmentNumber)
                    .Select(x => new LoanApplicationRepaymentInstallmentResponse(
                        x.Id,
                        x.InstallmentNumber,
                        x.DueDate,
                        x.PrincipalAmount,
                        x.RepaymentEntries
                            .OrderBy(entry => entry.RecordedAt)
                            .Select(entry => new LoanApplicationRepaymentEntryResponse(
                                entry.Id,
                                entry.IdempotencyKey,
                                entry.Amount,
                                entry.PaymentDate,
                                entry.RecordedByUserId,
                                entry.RecordedAt,
                                entry.Notes,
                                entry.ReceiptConfirmation is null
                                    ? null
                                    : new LoanApplicationRepaymentReceiptConfirmationResponse(
                                        entry.ReceiptConfirmation.Id,
                                        entry.ReceiptConfirmation.ConfirmedByUserId,
                                        entry.ReceiptConfirmation.ConfirmedAt,
                                        entry.ReceiptConfirmation.EvidenceNotes),
                                entry.Channel,
                                entry.FundingAccountId,
                                entry.TellerSessionId,
                                entry.BankTransferReference,
                                entry.IsReversed,
                                entry.ReversalJournalPostingId,
                                entry.ReversedByUserId,
                                entry.ReversedAt))
                            .ToList(),
                        x.InterestAmount,
                        x.LateFeeAmount))
                    .ToList(),
                application.RepaymentSchedule.TotalInterest,
                application.RepaymentSchedule.TermMonths,
                application.RepaymentSchedule.GracePeriodDays,
                application.RepaymentSchedule.PolicyGenerated,
                application.RepaymentSchedule.LateFeePercent),
        application.RestructuringRequests
            .OrderBy(x => x.RequestedAt)
            .Select(request => new LoanApplicationRestructuringRequestResponse(
                request.Id,
                request.IdempotencyKey,
                request.RequestNotes,
                request.RequestedByUserId,
                request.RequestedAt,
                request.Assessment is null
                    ? null
                    : new LoanApplicationRestructuringAssessmentResponse(
                        request.Assessment.Id,
                        request.Assessment.AssessmentNotes,
                        request.Assessment.AssessedByUserId,
                        request.Assessment.AssessedAt),
                    request.Status,
                    request.ReplacementPrincipalAmount,
                    request.ReplacementTermMonths,
                    request.EffectiveDate,
                    request.ApprovedByUserId,
                    request.ApprovedAt,
                    request.ApprovalNotes))
            .ToList(),
        application.CreatedAt,
        application.BranchId,
        application.LoanAccount is null
            ? null
            : ToLoanAccountResponse(application.LoanAccount),
        application.LoanProductPolicyVersion is null
            ? null
            : new LoanProductPolicyVersionResponse(
                application.LoanProductPolicyVersion.Id,
                application.LoanProductPolicyVersion.LoanProductId,
                application.LoanProductPolicyVersion.AnnualRatePercent,
                application.LoanProductPolicyVersion.InterestCalculationMethod,
                application.LoanProductPolicyVersion.MinimumTermMonths,
                application.LoanProductPolicyVersion.MaximumTermMonths,
                application.LoanProductPolicyVersion.RepaymentFrequency,
                application.LoanProductPolicyVersion.GracePeriodDays,
                application.LoanProductPolicyVersion.ProcessingFeePercent,
                application.LoanProductPolicyVersion.LateFeePercent,
                application.LoanProductPolicyVersion.RequiresGuarantor,
                application.LoanProductPolicyVersion.RequiresCollateral,
                application.LoanProductPolicyVersion.EffectiveFrom,
                application.LoanProductPolicyVersion.EffectiveTo,
                application.LoanProductPolicyVersion.CreatedAt,
                application.LoanProductPolicyVersion.CreatedById),
        application.RepaymentReversals
            .OrderBy(x => x.RequestedAt)
            .Select(x => new LoanApplicationRepaymentReversalResponse(
                x.Id,
                x.RepaymentEntryId,
                x.IdempotencyKey,
                x.Amount,
                x.ReversalDate,
                x.Reason,
                x.Status,
                x.RequestedByUserId,
                x.RequestedAt,
                x.ApprovedByUserId,
                x.ApprovedAt,
                x.ApprovalNotes,
                x.JournalPostingId))
            .ToList(),
        application.ChargeReversals
            .OrderBy(x => x.RequestedAt)
            .Select(x => new LoanChargeReversalResponse(
                x.Id,
                x.RepaymentInstallmentId,
                x.IdempotencyKey,
                x.Amount,
                x.ReversalDate,
                x.Reason,
                x.Status,
                x.RequestedByUserId,
                x.RequestedAt,
                x.ApprovedByUserId,
                x.ApprovedAt,
                x.ApprovalNotes,
                x.JournalPostingId))
            .ToList());

    private static LoanAccountResponse ToLoanAccountResponse(LoanAccount account) => new(
        account.Id,
        account.AccountReference,
        account.CurrencyCode,
        account.DisbursedPrincipal,
        account.PrincipalOutstanding,
        account.AccruedInterest,
        account.OutstandingCharges,
        account.TotalOutstanding,
        account.Status,
        account.LoanProductPolicyVersionId,
        account.BranchId,
        account.OpenedAt,
        account.OpenedByUserId,
        account.SubledgerEntries
            .OrderBy(x => x.TransactionDate)
            .ThenBy(x => x.PostedAt)
            .Select(x => new LoanAccountSubledgerEntryResponse(
                x.Id,
                x.Type,
                x.Amount,
                x.PrincipalDelta,
                x.InterestDelta,
                x.ChargesDelta,
                x.CurrencyCode,
                x.TransactionDate,
                x.JournalPostingId,
                x.PostedByUserId,
                x.PostedAt,
                x.Notes,
                x.RepaymentInstallmentId))
            .ToList(),
        account.LoanReceivableAccountId,
        account.InterestIncomeAccountId,
        account.ProcessingFeeIncomeAccountId,
        account.LateFeeIncomeAccountId,
        account.WriteOffExpenseAccountId,
        account.LifecycleActions
            .OrderBy(x => x.RequestedAt)
            .Select(x => new LoanAccountLifecycleActionResponse(
                x.Id,
                x.Type,
                x.Amount,
                x.EffectiveDate,
                x.FundingAccountId,
                x.Status,
                x.Notes,
                x.RequestedByUserId,
                x.RequestedAt,
                x.ApprovedByUserId,
                x.ApprovedAt,
                x.ApprovalNotes,
                x.RejectedByUserId,
                x.RejectedAt,
                x.RejectionReason,
                x.WaivedAmount,
                x.JournalPostingId))
            .ToList());

    private Task<LoanProductPolicyVersion?> GetEffectivePolicyVersionAsync(
        Guid loanProductId,
        DateTimeOffset instant,
        CancellationToken cancellationToken) =>
        db.LoanProductPolicyVersions
            .Where(x => x.LoanProductId == loanProductId &&
                x.EffectiveFrom <= instant &&
                (x.EffectiveTo == null || instant < x.EffectiveTo))
            .SingleOrDefaultAsync(cancellationToken);

    private static bool IsValidAmount(decimal amount) =>
        amount > 0 &&
        amount <= 99_999_999_999_999.9999m &&
        decimal.Round(amount, 4) == amount;

    private static string? NormalizePurpose(string? purpose) =>
        string.IsNullOrWhiteSpace(purpose) ? null : purpose.Trim();

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
