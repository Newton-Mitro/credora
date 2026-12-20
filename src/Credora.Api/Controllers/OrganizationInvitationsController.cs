using System.Security.Cryptography;
using System.Text;
using Credora.Api.Authorization;
using Credora.Api.Branches;
using Credora.Api.Contracts;
using Credora.Api.Email;
using Credora.Infrastructure.Data;
using Credora.Infrastructure.Identity;
using Credora.Infrastructure.Organization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Credora.Api.Controllers;

[ApiController]
[Route("api/v1")]
public sealed class OrganizationInvitationsController(
    CredoraDbContext db,
    UserManager<CredoraUser> users,
    RequestOrganizationContext organizationContext,
    IEmailDelivery emailDelivery,
    IOptions<SmtpEmailOptions> emailOptions,
    ILogger<OrganizationInvitationsController> logger) : ControllerBase
{
    private static readonly TimeSpan InvitationLifetime = TimeSpan.FromDays(7);

    [HttpPost("admin/organizations/{organizationId:guid}/owner-invitation")]
    [Authorize(Policy = PermissionCodes.PlatformAdministrator)]
    public async Task<IActionResult> CreateOwnerInvitation(
        Guid organizationId,
        CreateOrganizationOwnerInvitationRequest request,
        CancellationToken cancellationToken)
    {
        if (!await db.Organizations.AnyAsync(x => x.Id == organizationId, cancellationToken))
        {
            return NotFound("Organization was not found.");
        }

        organizationContext.SetOrganization(organizationId);
        var ownerRole = await db.OrganizationRoles.IgnoreQueryFilters()
            .Include(x => x.Permissions)
            .SingleOrDefaultAsync(
                x => x.OrganizationId == organizationId && x.Code == "OWNER",
                cancellationToken);
        if (ownerRole is null)
        {
            ownerRole = OrganizationPermissionCatalog.CreateOwnerRole(organizationId);
            db.OrganizationRoles.Add(ownerRole);
            await db.SaveChangesAsync(cancellationToken);
        }

        return await CreateInvitationAsync(
            organizationId,
            ownerRole,
            request.Email,
            request.DisplayName,
            isOwner: true,
            branchId: null,
            cancellationToken: cancellationToken);
    }

    [HttpPost("organization-access/{organizationId:guid}/invitations")]
    [Authorize(Policy = PermissionCodes.OrganizationStaffManage)]
    public async Task<IActionResult> CreateStaffInvitation(
        Guid organizationId,
        CreateOrganizationInvitationRequest request,
        CancellationToken cancellationToken)
    {
        if (organizationContext.OrganizationId != organizationId) return NotFound();
        if (!await OrganizationBranchValidator.IsValidAsync(db, request.BranchId, cancellationToken))
        {
            return ApiValidationResponses.FieldError(
                nameof(request.BranchId),
                "The selected branch was not found in this organization.");
        }

        var role = await db.OrganizationRoles
            .SingleOrDefaultAsync(x => x.Id == request.RoleId, cancellationToken);
        if (role is null || role.Code == "OWNER")
        {
            return ApiValidationResponses.FieldError(nameof(request.RoleId), "Select a valid staff role.");
        }

        return await CreateInvitationAsync(
            organizationId,
            role,
            request.Email,
            request.DisplayName,
            isOwner: false,
            branchId: request.BranchId,
            cancellationToken: cancellationToken);
    }

    private async Task<IActionResult> CreateInvitationAsync(
        Guid organizationId,
        OrganizationRole role,
        string emailAddress,
        string displayName,
        bool isOwner,
        Guid? branchId,
        CancellationToken cancellationToken)
    {
        if (!emailDelivery.IsConfigured)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                "Email delivery is not configured. No invitation was created.");
        }

        var email = emailAddress.Trim();
        var normalizedEmail = users.NormalizeEmail(email);
        if (normalizedEmail is null)
        {
            return ApiValidationResponses.FieldError(
                nameof(CreateOrganizationInvitationRequest.Email),
                "Enter a valid email address.");
        }
        if (await users.FindByEmailAsync(email) is not null)
        {
            return ApiValidationResponses.FieldError(
                nameof(CreateOrganizationInvitationRequest.Email),
                "An account already exists for this email address.",
                StatusCodes.Status409Conflict);
        }

        var now = DateTimeOffset.UtcNow;
        var token = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var invitation = new OrganizationInvitation
        {
            OrganizationId = organizationId,
            Email = email,
            NormalizedEmail = normalizedEmail,
            DisplayName = displayName.Trim(),
            RoleId = role.Id,
            BranchId = branchId,
            TokenHash = HashToken(token),
            ExpiresAt = now.Add(InvitationLifetime)
        };

        if (db.Database.IsRelational())
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            if (!await OrganizationStaffSeatCapacity.LockOrganizationRowAsync(db, organizationId, cancellationToken))
            {
                return NotFound("Organization was not found.");
            }

            var conflict = await ValidateSeatAndInvitationAsync(
                organizationId, role, normalizedEmail, isOwner, now, cancellationToken);
            if (conflict is not null) return conflict;

            db.OrganizationInvitations.Add(invitation);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        else
        {
            var conflict = await ValidateSeatAndInvitationAsync(
                organizationId, role, normalizedEmail, isOwner, now, cancellationToken);
            if (conflict is not null) return conflict;

            db.OrganizationInvitations.Add(invitation);
            await db.SaveChangesAsync(cancellationToken);
        }

        var uriBuilder = new UriBuilder(
            $"{emailOptions.Value.VerificationBaseUrl.TrimEnd('/')}/accept-invitation")
        {
            Query = $"invitationId={invitation.Id:D}",
            Fragment = $"token={token}"
        };

        try
        {
            await emailDelivery.SendOrganizationInvitationAsync(
                invitation.Email,
                invitation.DisplayName,
                (await db.Organizations.AsNoTracking()
                    .FirstAsync(x => x.Id == organizationId, cancellationToken)).Name,
                role.Name,
                uriBuilder.Uri,
                invitation.ExpiresAt,
                cancellationToken);
        }
        catch (EmailDeliveryException exception)
        {
            invitation.RevokedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(cancellationToken);
            logger.LogError(exception,
                "Could not deliver organization invitation for organization {OrganizationId}.",
                organizationId);
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                "Invitation email could not be delivered. No active invitation remains.");
        }

        return Accepted(new OrganizationInvitationResponse(
            invitation.Id,
            invitation.Email,
            invitation.ExpiresAt));
    }

    private async Task<IActionResult?> ValidateSeatAndInvitationAsync(
        Guid organizationId,
        OrganizationRole role,
        string normalizedEmail,
        bool isOwner,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var hasPendingInvitation = await db.OrganizationInvitations.IgnoreQueryFilters()
            .AnyAsync(x =>
                x.OrganizationId == organizationId &&
                x.NormalizedEmail == normalizedEmail &&
                x.AcceptedAt == null &&
                x.RevokedAt == null &&
                x.ExpiresAt > now,
                cancellationToken);
        if (hasPendingInvitation)
        {
            return ApiValidationResponses.FieldError(
                nameof(CreateOrganizationInvitationRequest.Email),
                "A pending invitation already exists for this email address.",
                StatusCodes.Status409Conflict);
        }

        if (isOwner)
        {
            var ownerExists = await db.OrganizationUserAssignments.IgnoreQueryFilters()
                .AnyAsync(x =>
                    x.OrganizationId == organizationId &&
                    x.RoleId == role.Id &&
                    x.IsActive &&
                    x.User.IsActive &&
                    x.User.EmailConfirmed,
                    cancellationToken);
            var ownerInvitationExists = await db.OrganizationInvitations.IgnoreQueryFilters()
                .AnyAsync(x =>
                    x.OrganizationId == organizationId &&
                    x.RoleId == role.Id &&
                    x.AcceptedAt == null &&
                    x.RevokedAt == null &&
                    x.ExpiresAt > now,
                    cancellationToken);
            if (ownerExists || ownerInvitationExists)
            {
                return Conflict("This organization already has an active owner or a pending owner invitation.");
            }
        }

        var capacity = await OrganizationStaffSeatCapacity.GetAsync(
            db, organizationId, now, cancellationToken);
        if (capacity is null) return NotFound("Organization was not found.");
        if (capacity.AvailableSeats == 0)
        {
            return Conflict("The organization has reached its staff seat limit.");
        }

        return null;
    }

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
