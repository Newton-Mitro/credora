using System.Security.Cryptography;
using System.Text;
using Credora.Api.Contracts;
using Credora.Infrastructure.Data;
using Credora.Infrastructure.Identity;
using Credora.Infrastructure.Organization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Credora.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/v1/invitations")]
public sealed class InvitationAcceptanceController(
    CredoraDbContext db,
    UserManager<CredoraUser> users,
    RequestOrganizationContext organizationContext) : ControllerBase
{
    [HttpPost("accept")]
    public async Task<IActionResult> Accept(
        AcceptOrganizationInvitationRequest request,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var tokenHash = HashToken(request.Token);
        var invitation = await db.OrganizationInvitations.IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.Id == request.InvitationId &&
                x.TokenHash == tokenHash &&
                x.AcceptedAt == null &&
                x.RevokedAt == null &&
                x.ExpiresAt > now,
                cancellationToken);
        if (invitation is null)
        {
            return BadRequest("This invitation is invalid, expired, or has already been used.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var claimed = await db.OrganizationInvitations.IgnoreQueryFilters()
            .Where(x =>
                x.Id == invitation.Id &&
                x.TokenHash == tokenHash &&
                x.AcceptedAt == null &&
                x.RevokedAt == null &&
                x.ExpiresAt > now)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(x => x.AcceptedAt, now)
                    .SetProperty(x => x.UpdatedAt, now),
                cancellationToken);
        if (claimed != 1)
        {
            await transaction.RollbackAsync(cancellationToken);
            return BadRequest("This invitation is invalid, expired, or has already been used.");
        }

        var user = new CredoraUser
        {
            UserName = invitation.Email,
            Email = invitation.Email,
            EmailConfirmed = true,
            DisplayName = invitation.DisplayName,
            IsActive = true
        };
        var createResult = await users.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);
            if (createResult.Errors.Any(x =>
                    x.Code is "DuplicateEmail" or "DuplicateUserName"))
            {
                return Conflict("An account already exists for this invitation.");
            }

            return BadRequest(new
            {
                errors = createResult.Errors.Select(x => x.Code).Distinct().ToArray()
            });
        }

        organizationContext.SetOrganization(invitation.OrganizationId);
        organizationContext.SetActor(user.Id);
        db.OrganizationUserAssignments.Add(new OrganizationUserAssignment
        {
            UserId = user.Id,
            OrganizationId = invitation.OrganizationId,
            RoleId = invitation.RoleId,
            BranchId = invitation.BranchId,
            IsActive = true,
            RoleAssignments =
            [
                new OrganizationUserAssignmentRole
                {
                    UserId = user.Id,
                    OrganizationId = invitation.OrganizationId,
                    RoleId = invitation.RoleId
                }
            ]
        });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return NoContent();
    }

    private static string HashToken(string token)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }
}
