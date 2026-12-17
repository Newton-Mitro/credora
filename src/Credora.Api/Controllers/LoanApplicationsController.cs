using System.Data;
using Credora.Api.Authorization;
using Credora.Api.Branches;
using Credora.Api.Contracts;
using Credora.Application.Abstractions;
using Credora.Domain.Accounting;
using Credora.Domain.Deposits;
using Credora.Domain.Loans;
using Credora.Domain.Organizations;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace Credora.Api.Controllers;

[ApiController]
[Route("api/v1/loan-applications")]
public sealed class LoanApplicationsController(
    CredoraDbContext db,
    IOrganizationContext organization,
    ICurrentActorContext actor) : ControllerBase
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
            .Include(x => x.DisbursementRequests)
            .Include(x => x.RepaymentSchedule)
                .ThenInclude(x => x!.Installments)
                    .ThenInclude(x => x.RepaymentEntries)
                        .ThenInclude(x => x.ReceiptConfirmation)
            .Include(x => x.RestructuringRequests)
                .ThenInclude(x => x.Assessment)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
        return Ok(applications.Select(ToResponse).ToList());
    }

    [HttpGet("paged")]
    [Authorize(Policy = PermissionCodes.LoanApplicationRead)]
    public async Task<ActionResult<PagedResponse<LoanApplicationResponse>>> GetPaged(
        [FromQuery] PaginationQuery pagination,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!pagination.IsValid) return BadRequest(PaginationQuery.InvalidMessage);

        var query = db.LoanApplications.AsNoTracking();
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
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Skip((int)pagination.Offset)
            .Take(pagination.PageSize)
            .ToListAsync(cancellationToken);

        return Ok(new PagedResponse<LoanApplicationResponse>(
            applications.Select(ToResponse).ToList(),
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
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        return application is null ? NotFound() : Ok(ToResponse(application));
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
        return CreatedAtAction(nameof(GetById), new { id = application.Id }, ToResponse(application));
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

        return Ok(ToResponse(application));
    }

    [HttpPost("{id:guid}/disbursement-records")]
    [Authorize(Policy = PermissionCodes.LoanApplicationDisbursementAccess)]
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
                    ? Ok(ToResponse(application))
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
            return Ok(ToResponse(application));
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
    [Authorize(Policy = PermissionCodes.LoanApplicationDisbursementAccess)]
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
                availableCash));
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
    [Authorize(Policy = PermissionCodes.LoanApplicationDisbursementAccess)]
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
                return Ok(ToResponse(application));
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

            var accountIds = new[]
            {
                disbursementRequest.LoanReceivableAccountId,
                disbursementRequest.FundingAccountId
            }.Distinct().ToArray();
            var eligibleAccounts = await db.ChartOfAccounts.CountAsync(
                account => accountIds.Contains(account.Id) &&
                           account.AccountType == ChartAccountType.Asset &&
                           account.IsActive &&
                           account.AllowDirectPosting,
                cancellationToken);
            if (accountIds.Length != 2 || eligibleAccounts != 2)
            {
                return Conflict("The loan receivable and funding accounts must be different active, posting-enabled asset accounts.");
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
            var lines = new[]
            {
                new JournalVoucherLine
                {
                    Id = Guid.NewGuid(),
                    OrganizationId = application.OrganizationId,
                    JournalVoucherId = voucherId,
                    ChartOfAccountId = disbursementRequest.LoanReceivableAccountId,
                    Side = JournalEntrySide.Debit,
                    Amount = disbursementRequest.Amount,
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
                branchId,
                actor.UserId.Value,
                posting.PostedAt);
            application.LoanAccount = loanAccount;
            db.LoanAccounts.Add(loanAccount);
            db.JournalVouchers.Add(voucher);
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            return Ok(ToResponse(application));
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
    [Authorize(Policy = PermissionCodes.LoanApplicationDisbursementAccess)]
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
            return Ok(ToResponse(application));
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

        return Ok(ToResponse(application));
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

        return Ok(ToResponse(application));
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
            return Conflict("The application changed while the repayment entry was being saved. Reload and try again.");
        }

        return Ok(ToResponse(application));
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
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (application is null) return NotFound();

        try
        {
            application.ConfirmRepaymentEntryReceipt(
                entryId,
                actor.UserId.Value,
                DateTimeOffset.UtcNow,
                request.EvidenceNotes);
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
            return Conflict("The application changed while the receipt was being confirmed. Reload and try again.");
        }

        return Ok(ToResponse(application));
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

        return Ok(ToResponse(application));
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

        return Ok(ToResponse(application));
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

        return Ok(ToResponse(application));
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

        try
        {
            application.AssessEligibility(
                decision,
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
            return Conflict("The application was assessed by another reviewer. Reload the application.");
        }

        return Ok(ToResponse(application));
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
            application.RecordApprovalDecision(
                decision,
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
            return Conflict("The application decision changed concurrently. Reload the application.");
        }

        return Ok(ToResponse(application));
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
            application.AddGuarantor(request.GuarantorCustomerId, request.Relationship, request.Notes);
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

        return Ok(ToResponse(application));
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
        if (request.OwnerCustomerId.HasValue &&
            !await db.Customers.AnyAsync(x => x.Id == request.OwnerCustomerId.Value, cancellationToken))
        {
            return NotFound("Collateral owner customer was not found in the active organization.");
        }

        var application = await LoadSecurityCaptureApplication(id, cancellationToken);
        if (application is null) return NotFound();

        try
        {
            application.AddCollateral(
                request.Type,
                request.Description,
                request.OwnerCustomerId,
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
            return Conflict("The application changed while collateral was being recorded. Reload and try again.");
        }

        return Ok(ToResponse(application));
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

        return Ok(ToResponse(application));
    }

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

        return session.OpeningCash +
               incomingTransfers -
               acceptedOutgoingTransfers +
               postedDepositCash -
               postedLoanDisbursements -
               pendingOutgoingTransfers -
               pendingWithdrawals -
               pendingLoanDisbursements;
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
                x.CreatedAt))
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
                                        entry.ReceiptConfirmation.EvidenceNotes)))
                            .ToList()))
                    .ToList()),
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
                        request.Assessment.AssessedAt)))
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
                application.LoanProductPolicyVersion.CreatedById));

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
                x.Notes))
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
