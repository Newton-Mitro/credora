using Credora.Api.Contracts;
using Credora.Api.Authorization;
using Credora.Application.Abstractions;
using Credora.Domain.Customers;
using Credora.Domain.Deposits;
using Credora.Domain.Memberships;
using Credora.Domain.Shares;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Credora.Api.Controllers;

[ApiController]
[Route("api/v1/membership-applications")]
public sealed class MembershipApplicationsController(
    CredoraDbContext db,
    IOrganizationContext organization,
    ICurrentActorContext actor) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = PermissionCodes.MembershipRead)]
    public async Task<ActionResult<IReadOnlyList<MembershipApplicationResponse>>> GetAll(CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");

        var applications = await ResponseQuery()
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);

        return Ok(applications.Select(ToResponse).ToList());
    }

    [HttpGet("paged")]
    [Authorize(Policy = PermissionCodes.MembershipRead)]
    public async Task<ActionResult<PagedResponse<MembershipApplicationResponse>>> GetPaged(
        [FromQuery] PaginationQuery pagination,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!pagination.IsValid) return BadRequest(PaginationQuery.InvalidMessage);

        var query = db.MembershipApplications.AsNoTracking();
        var totalCount = await query.CountAsync(cancellationToken);
        var applications = await ResponseQuery()
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Skip((int)pagination.Offset)
            .Take(pagination.PageSize)
            .ToListAsync(cancellationToken);

        return Ok(new PagedResponse<MembershipApplicationResponse>(
            applications.Select(ToResponse).ToList(),
            pagination.Page,
            pagination.PageSize,
            totalCount));
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = PermissionCodes.MembershipRead)]
    public async Task<ActionResult<MembershipApplicationResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");

        var application = await ResponseQuery().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        return application is null ? NotFound() : Ok(ToResponse(application));
    }

    [HttpPost]
    [Authorize(Policy = PermissionCodes.MembershipApply)]
    public async Task<ActionResult<MembershipApplicationResponse>> Create(
        CreateMembershipApplicationRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!await db.Customers.AnyAsync(x => x.Id == request.CustomerId, cancellationToken))
        {
            return NotFound("Customer was not found in the active organization.");
        }

        var application = new MembershipApplication
        {
            OrganizationId = organization.OrganizationId.Value,
            CustomerId = request.CustomerId,
            ApplicationNumber = $"MA-{Guid.NewGuid():N}".ToUpperInvariant()
        };

        db.MembershipApplications.Add(application);
        AddCustomerActivity(request.CustomerId, CustomerActivityType.MembershipApplicationDraftCreated);
        await db.SaveChangesAsync(cancellationToken);
        var response = await ResponseQuery().FirstAsync(x => x.Id == application.Id, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = application.Id }, ToResponse(response));
    }

    [HttpPost("{id:guid}/submit")]
    [Authorize(Policy = PermissionCodes.MembershipApply)]
    public async Task<ActionResult<MembershipApplicationResponse>> Submit(Guid id, CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();

        var application = await db.MembershipApplications.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (application is null) return NotFound();

        var customer = await db.Customers.FirstOrDefaultAsync(x => x.Id == application.CustomerId, cancellationToken);
        if (customer is null) return NotFound("Customer was not found in the active organization.");

        var alreadyMember = await db.Members.AnyAsync(x => x.CustomerId == customer.Id, cancellationToken);
        var hasActiveSavingsAccount = await db.DepositAccounts.AnyAsync(
            x => x.CustomerId == customer.Id &&
                 x.Status == DepositAccountStatus.Active &&
                 x.Product.Type == DepositProductType.Savings,
            cancellationToken);
        try
        {
            application.Submit(
                customer.IsEligibleForMembership(DateOnly.FromDateTime(DateTime.UtcNow)),
                customer.Status == CustomerStatus.Verified,
                alreadyMember,
                hasActiveSavingsAccount,
                actor.UserId.Value,
                DateTimeOffset.UtcNow);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(exception.Message);
        }

        AddCustomerActivity(application.CustomerId, CustomerActivityType.MembershipApplicationSubmitted);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The application changed while it was being submitted. Reload and try again.");
        }

        return Ok(await GetResponseAsync(id, cancellationToken));
    }

    [HttpPost("{id:guid}/review")]
    [Authorize(Policy = PermissionCodes.MembershipReview)]
    public async Task<ActionResult<MembershipApplicationResponse>> ReviewEligibility(
        Guid id,
        ReviewMembershipApplicationRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (!request.Decision.HasValue || !Enum.IsDefined(request.Decision.Value))
        {
            return BadRequest("A valid eligibility decision is required.");
        }

        var application = await db.MembershipApplications.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (application is null) return NotFound();

        try
        {
            application.ReviewEligibility(
                request.Decision.Value,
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
            return Conflict("The application was reviewed by another user. Reload the application queue.");
        }

        return Ok(await GetResponseAsync(id, cancellationToken));
    }

    [HttpPost("{id:guid}/share-subscriptions")]
    [Authorize(Policy = PermissionCodes.MembershipSubscriptionRecordAccess)]
    public async Task<ActionResult<ShareSubscriptionResponse>> RequestShareSubscription(
        Guid id,
        CreateShareSubscriptionRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (request.ShareProductId == Guid.Empty)
        {
            return BadRequest("A share product is required.");
        }

        var application = await db.MembershipApplications.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (application is null) return NotFound();
        if (application.Status != MembershipApplicationStatus.Eligible)
        {
            return Conflict("The application must pass eligibility review before recording a share subscription.");
        }

        var product = await db.ShareProducts.FirstOrDefaultAsync(
            x => x.Id == request.ShareProductId && x.IsActive,
            cancellationToken);
        if (product is null) return NotFound("An active share product was not found in the organization.");

        var now = DateTimeOffset.UtcNow;
        var policyVersion = await db.ShareProductPolicyVersions
            .Where(x => x.ShareProductId == product.Id &&
                        x.EffectiveFrom <= now &&
                        (!x.EffectiveTo.HasValue || now < x.EffectiveTo.Value))
            .OrderByDescending(x => x.EffectiveFrom)
            .FirstOrDefaultAsync(cancellationToken);
        if (policyVersion is null)
        {
            return Conflict("No effective share-product policy is available for this subscription.");
        }

        var existingUnits = await db.ShareSubscriptions
            .Where(x => x.MembershipApplicationId == id &&
                        x.ShareProductId == product.Id &&
                        x.Status != ShareSubscriptionStatus.Rejected)
            .SumAsync(x => (decimal?)x.Units, cancellationToken) ?? 0m;
        ShareSubscription subscription;
        try
        {
            subscription = ShareSubscription.Request(
                organization.OrganizationId.Value,
                application.Id,
                product,
                policyVersion,
                request.Units,
                actor.UserId.Value,
                now,
                existingUnits);
            application.RecordShareSubscriptionChange();
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(exception.Message);
        }

        db.ShareSubscriptions.Add(subscription);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The membership application changed while the subscription was being recorded. Reload and try again.");
        }

        var response = await GetResponseAsync(id, cancellationToken);
        return Ok(response!.ShareSubscriptions.Single(x => x.Id == subscription.Id));
    }

    [HttpPost("{id:guid}/share-subscriptions/{subscriptionId:guid}/decision")]
    [Authorize(Policy = PermissionCodes.MembershipSubscriptionApprovalAccess)]
    public async Task<ActionResult<ShareSubscriptionResponse>> DecideShareSubscription(
        Guid id,
        Guid subscriptionId,
        DecideShareSubscriptionRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (!request.Decision.HasValue || !Enum.IsDefined(request.Decision.Value))
        {
            return BadRequest("A valid share subscription decision is required.");
        }

        var application = await db.MembershipApplications.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (application is null) return NotFound();
        var subscription = await db.ShareSubscriptions.FirstOrDefaultAsync(
            x => x.Id == subscriptionId && x.MembershipApplicationId == id,
            cancellationToken);
        if (subscription is null) return NotFound();

        ShareSubscriptionDecisionRecord decisionRecord;
        try
        {
            decisionRecord = subscription.Decide(
                request.Decision.Value,
                actor.UserId.Value,
                DateTimeOffset.UtcNow,
                request.Notes);
            application.RecordShareSubscriptionChange();
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(exception.Message);
        }

        db.ShareSubscriptionDecisionRecords.Add(decisionRecord);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The subscription or membership application changed while it was being decided. Reload and try again.");
        }

        var response = await GetResponseAsync(id, cancellationToken);
        return Ok(response!.ShareSubscriptions.Single(x => x.Id == subscriptionId));
    }

    [HttpPost("{id:guid}/final-decision")]
    [Authorize(Policy = PermissionCodes.MembershipFinalApprovalAccess)]
    public async Task<ActionResult<MembershipApplicationResponse>> RecordFinalDecision(
        Guid id,
        FinalMembershipDecisionRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (!request.Decision.HasValue || !Enum.IsDefined(request.Decision.Value))
        {
            return BadRequest("A valid final membership decision is required.");
        }

        var application = await db.MembershipApplications.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (application is null) return NotFound();

        if (request.Decision.Value == MembershipApplicationDecision.Approved)
        {
            var customer = await db.Customers.FirstOrDefaultAsync(
                x => x.Id == application.CustomerId,
                cancellationToken);
            if (customer is null) return NotFound("Customer was not found in the active organization.");
            if (customer.Status != CustomerStatus.Verified ||
                !customer.IsEligibleForMembership(DateOnly.FromDateTime(DateTime.UtcNow)))
            {
                return Conflict("The customer must remain KYC-verified and membership-eligible through final approval.");
            }
            if (await db.Members.AnyAsync(x => x.CustomerId == application.CustomerId, cancellationToken))
            {
                return Conflict("The customer already has a membership in this organization.");
            }
            var hasActiveSavingsAccount = await db.DepositAccounts.AnyAsync(
                x => x.CustomerId == application.CustomerId &&
                     x.Status == DepositAccountStatus.Active &&
                     x.Product.Type == DepositProductType.Savings,
                cancellationToken);
            if (!hasActiveSavingsAccount)
            {
                return Conflict("An active savings account must remain open through final membership approval.");
            }
        }

        var hasApprovedSubscription = await db.ShareSubscriptions.AnyAsync(
            x => x.MembershipApplicationId == id && x.Status == ShareSubscriptionStatus.Approved,
            cancellationToken);
        var hasPendingSubscription = await db.ShareSubscriptions.AnyAsync(
            x => x.MembershipApplicationId == id && x.Status == ShareSubscriptionStatus.PendingApproval,
            cancellationToken);
        var now = DateTimeOffset.UtcNow;
        try
        {
            application.RecordFinalDecision(
                request.Decision.Value,
                hasApprovedSubscription,
                hasPendingSubscription,
                actor.UserId.Value,
                now,
                request.Notes);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(exception.Message);
        }

        if (request.Decision.Value == MembershipApplicationDecision.Approved)
        {
            db.Members.Add(new Member
            {
                OrganizationId = organization.OrganizationId.Value,
                CustomerId = application.CustomerId,
                MemberNumber = $"MB-{Guid.NewGuid():N}".ToUpperInvariant(),
                Status = MemberStatus.Active,
                ActivatedAt = now
            });
        }

        AddCustomerActivity(
            application.CustomerId,
            request.Decision.Value == MembershipApplicationDecision.Approved
                ? CustomerActivityType.MembershipApplicationApproved
                : CustomerActivityType.MembershipApplicationRejected);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The application was finalized by another user. Reload the application queue.");
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "IX_members_OrganizationId_CustomerId"
            })
        {
            return Conflict("The customer already has a membership in this organization.");
        }

        return Ok(await GetResponseAsync(id, cancellationToken));
    }

    private IQueryable<MembershipApplication> ResponseQuery() =>
        db.MembershipApplications.AsNoTracking().AsSplitQuery()
            .Include(x => x.ShareSubscriptions)
                .ThenInclude(x => x.ShareProduct)
            .Include(x => x.ShareSubscriptions)
                .ThenInclude(x => x.ShareProductPolicyVersion)
            .Include(x => x.ShareSubscriptions)
                .ThenInclude(x => x.DecisionRecord);

    private async Task<MembershipApplicationResponse?> GetResponseAsync(Guid id, CancellationToken cancellationToken)
    {
        var application = await ResponseQuery().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        return application is null ? null : ToResponse(application);
    }

    private static MembershipApplicationResponse ToResponse(MembershipApplication application) =>
        new(
            application.Id,
            application.CustomerId,
            application.ApplicationNumber,
            application.Status,
            application.SubmittedAt,
            application.SubmittedByUserId,
            application.ReviewedByUserId,
            application.ReviewedAt,
            application.ReviewNotes,
            application.FinalReviewedByUserId,
            application.FinalReviewedAt,
            application.FinalReviewNotes,
            application.CreatedAt,
            application.ShareSubscriptions.OrderBy(x => x.CreatedAt).Select(ToResponse).ToList());

    private static ShareSubscriptionResponse ToResponse(ShareSubscription subscription) =>
        new(
            subscription.Id,
            subscription.MembershipApplicationId,
            subscription.ShareProductId,
            subscription.ShareProduct?.Code ?? string.Empty,
            subscription.ShareProduct?.Name ?? string.Empty,
            subscription.ShareProductPolicyVersion?.ShareClass ?? string.Empty,
            subscription.Units,
            subscription.UnitValue,
            subscription.TotalValue,
            subscription.CurrencyCode,
            subscription.Status,
            subscription.RequestedByUserId,
            subscription.CreatedAt,
            subscription.DecisionRecord?.DecidedByUserId,
            subscription.DecisionRecord?.DecidedAt,
            subscription.DecisionRecord?.Notes);

    private void AddCustomerActivity(Guid customerId, CustomerActivityType activityType)
    {
        db.CustomerActivities.Add(new CustomerActivity
        {
            OrganizationId = organization.OrganizationId!.Value,
            CustomerId = customerId,
            ActivityType = activityType
        });
    }
}
