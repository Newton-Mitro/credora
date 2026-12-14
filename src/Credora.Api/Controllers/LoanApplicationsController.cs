using Credora.Api.Authorization;
using Credora.Api.Branches;
using Credora.Api.Contracts;
using Credora.Application.Abstractions;
using Credora.Domain.Loans;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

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
            .Include(x => x.Sanction)
            .Include(x => x.DisbursementRecord)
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
            .Include(x => x.Sanction)
            .Include(x => x.DisbursementRecord)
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
            .Include(x => x.Sanction)
            .Include(x => x.DisbursementRecord)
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

        var application = await db.LoanApplications.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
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

        var policyVersionId = application.LoanProductId == product.Id
            ? application.LoanProductPolicyVersionId
            : null;
        if (!policyVersionId.HasValue)
        {
            var policyVersion = await GetEffectivePolicyVersionAsync(
                product.Id, DateTimeOffset.UtcNow, cancellationToken);
            if (policyVersion is null) return Conflict("The selected loan product has no effective policy version.");
            policyVersionId = policyVersion.Id;
        }

        try
        {
            application.ReviseDraft(
                request.CustomerId,
                product.Id,
                request.RequestedAmount,
                product.CurrencyCode,
                NormalizePurpose(request.Purpose),
                policyVersionId);
            application.BranchId = branchId;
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
        if (!IsValidAmount(request.Amount))
        {
            return BadRequest("Recorded amount must be positive and have at most four decimal places.");
        }
        if (string.IsNullOrWhiteSpace(request.Notes) || request.Notes.Trim().Length > 1000)
        {
            return BadRequest("Disbursement notes are required and cannot exceed 1000 characters.");
        }

        var application = await db.LoanApplications.AsSplitQuery()
            .Include(x => x.EligibilityAssessments)
            .Include(x => x.Approvals)
            .Include(x => x.Guarantors)
            .Include(x => x.Collateral)
            .Include(x => x.Sanction)
            .Include(x => x.DisbursementRecord)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (application is null) return NotFound();

        try
        {
            application.RecordDisbursement(
                request.Amount,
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
            return Conflict("The application changed while the disbursement record was being saved. Reload and try again.");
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
            .Include(x => x.Approvals)
            .Include(x => x.Guarantors)
            .Include(x => x.Collateral)
            .Include(x => x.Sanction)
            .Include(x => x.DisbursementRecord)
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
            .Include(x => x.Approvals)
            .Include(x => x.Guarantors)
            .Include(x => x.Collateral)
            .Include(x => x.Sanction)
            .Include(x => x.DisbursementRecord)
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
            .Include(x => x.Approvals)
            .Include(x => x.Guarantors)
            .Include(x => x.Collateral)
            .Include(x => x.Sanction)
            .Include(x => x.DisbursementRecord)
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
            .Include(x => x.Approvals)
            .Include(x => x.Sanction)
            .Include(x => x.DisbursementRecord)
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
            .Include(x => x.Approvals)
            .Include(x => x.Sanction)
            .Include(x => x.DisbursementRecord)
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

        var application = await db.LoanApplications.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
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

        var application = await db.LoanApplications.AsSplitQuery()
            .Include(x => x.EligibilityAssessments)
            .Include(x => x.Approvals)
            .Include(x => x.Guarantors)
            .Include(x => x.Collateral)
            .Include(x => x.Sanction)
            .Include(x => x.DisbursementRecord)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (application is null) return NotFound();

        try
        {
            application.RecordSanction(
                request.SanctionedAmount,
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
            return Conflict("The application changed while the sanction was being recorded. Reload and try again.");
        }

        return Ok(ToResponse(application));
    }

    private Task<LoanApplication?> LoadSecurityCaptureApplication(Guid id, CancellationToken cancellationToken) =>
        db.LoanApplications
            .AsSplitQuery()
            .Include(x => x.EligibilityAssessments)
            .Include(x => x.Approvals)
            .Include(x => x.Guarantors)
            .Include(x => x.Collateral)
            .Include(x => x.Sanction)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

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
                application.Sanction.CurrencyCode,
                application.Sanction.SanctionedByUserId,
                application.Sanction.SanctionedAt,
                application.Sanction.Notes),
        application.DisbursementRecord is null
            ? null
            : new LoanApplicationDisbursementRecordResponse(
                application.DisbursementRecord.Id,
                application.DisbursementRecord.Amount,
                application.DisbursementRecord.CurrencyCode,
                application.DisbursementRecord.RecordedByUserId,
                application.DisbursementRecord.RecordedAt,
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
        application.BranchId);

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
}
