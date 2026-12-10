using System.Security.Cryptography;
using System.Text;
using Credora.Api.Authorization;
using Credora.Api.Contracts;
using Credora.Api.Email;
using Credora.Infrastructure.Data;
using Credora.Infrastructure.Identity;
using Credora.Infrastructure.Organization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Identity;

namespace Credora.Api.Controllers;

[ApiController]
[Authorize(Policy = PermissionCodes.PlatformAdministrator)]
[Route("api/v1/admin/organizations/{organizationId:guid}/invitations")]
public sealed class OrganizationInvitationsController(
    CredoraDbContext db,
    UserManager<CredoraUser> users,
    RequestOrganizationContext organizationContext,
    IEmailDelivery emailDelivery,
    IOptions<SmtpEmailOptions> emailOptions,
    ILogger<OrganizationInvitationsController> logger) : ControllerBase
{
    private static readonly TimeSpan InvitationLifetime = TimeSpan.FromDays(7);

    [HttpPost]
    public async Task<ActionResult<OrganizationInvitationResponse>> Create(
        Guid organizationId,
        CreateOrganizationInvitationRequest request,
        CancellationToken cancellationToken)
    {
        if (!await db.Organizations.AnyAsync(x => x.Id == organizationId, cancellationToken))
        {
            return NotFound("Organization was not found.");
        }

        var role = await db.OrganizationRoles.IgnoreQueryFilters()
            .FirstOrDefaultAsync(
                x => x.Id == request.RoleId && x.OrganizationId == organizationId,
                cancellationToken);
        if (role is null) return NotFound("Role was not found in the organization.");

        if (!emailDelivery.IsConfigured)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                "Email delivery is not configured. No invitation was created.");
        }

        var email = request.Email.Trim();
        var normalizedEmail = users.NormalizeEmail(email);
        if (normalizedEmail is null) return BadRequest("Email address is invalid.");
        if (await users.FindByEmailAsync(email) is not null)
        {
            return Conflict("An account already exists for this email address.");
        }

        var now = DateTimeOffset.UtcNow;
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
            return Conflict("A pending invitation already exists for this email address.");
        }

        var token = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var invitation = new OrganizationInvitation
        {
            OrganizationId = organizationId,
            Email = email,
            NormalizedEmail = normalizedEmail,
            DisplayName = request.DisplayName.Trim(),
            RoleId = role.Id,
            TokenHash = HashToken(token),
            ExpiresAt = now.Add(InvitationLifetime)
        };

        organizationContext.SetOrganization(organizationId);
        db.OrganizationInvitations.Add(invitation);
        await db.SaveChangesAsync(cancellationToken);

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

    private static string HashToken(string token)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }
}
