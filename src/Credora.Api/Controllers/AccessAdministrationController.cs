using Credora.Api.Authorization;
using Credora.Api.Contracts;
using Credora.Application.Abstractions;
using Credora.Infrastructure.Data;
using Credora.Infrastructure.Identity;
using Credora.Infrastructure.Organization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Credora.Api.Controllers;

[ApiController]
[Authorize(Policy = PermissionCodes.PlatformAdministrator)]
[Route("api/v1/admin/organizations/{organizationId:guid}")]
public sealed class AccessAdministrationController(
    CredoraDbContext db,
    RequestOrganizationContext organizationContext) : ControllerBase
{
    private static readonly HashSet<string> AllowedPermissions =
    [
        PermissionCodes.BranchRead,
        PermissionCodes.BranchManage,
        PermissionCodes.CustomerRead,
        PermissionCodes.CustomerCreate,
        PermissionCodes.CustomerVerify,
        PermissionCodes.MembershipRead,
        PermissionCodes.MembershipApply,
        PermissionCodes.MembershipReview,
        PermissionCodes.MembershipSubscriptionRecord,
        PermissionCodes.MembershipSubscriptionApprove,
        PermissionCodes.MembershipFinalApprove,
        PermissionCodes.MemberRead,
        PermissionCodes.MemberManage,
        PermissionCodes.ShareProductRead,
        PermissionCodes.ShareProductManage,
        PermissionCodes.DepositProductRead,
        PermissionCodes.DepositProductManage,
        PermissionCodes.LoanProductRead,
        PermissionCodes.LoanProductManage,
        PermissionCodes.LoanApplicationRead,
        PermissionCodes.LoanApplicationCreate,
        PermissionCodes.LoanApplicationSubmit,
        PermissionCodes.LoanApplicationAssess,
        PermissionCodes.LoanApplicationApprove,
        PermissionCodes.LoanApplicationSecurityCapture,
        PermissionCodes.LoanApplicationSanction,
        PermissionCodes.LoanApplicationRecordDisbursement,
        PermissionCodes.LoanApplicationRecordRepaymentSchedule,
        PermissionCodes.LoanApplicationRecordRepayment,
        PermissionCodes.LoanApplicationConfirmRepayment,
        PermissionCodes.LoanApplicationRecordRestructuringRequest,
        PermissionCodes.LoanApplicationAssessRestructuringRequest,
        PermissionCodes.ChartOfAccountsRead,
        PermissionCodes.ChartOfAccountsManage
    ];

    [HttpGet("roles")]
    public async Task<ActionResult<IReadOnlyList<OrganizationRole>>> GetRoles(
        Guid organizationId,
        CancellationToken cancellationToken)
    {
        if (!await db.Organizations.AnyAsync(x => x.Id == organizationId, cancellationToken)) return NotFound();
        organizationContext.SetOrganization(organizationId);

        return await db.OrganizationRoles.AsNoTracking()
            .Include(x => x.Permissions)
            .OrderBy(x => x.Code)
            .ToListAsync(cancellationToken);
    }

    [HttpPost("roles")]
    public async Task<ActionResult<OrganizationRole>> CreateRole(
        Guid organizationId,
        CreateOrganizationRoleRequest request,
        CancellationToken cancellationToken)
    {
        if (!await db.Organizations.AnyAsync(x => x.Id == organizationId, cancellationToken)) return NotFound();

        var code = request.Code.Trim().ToUpperInvariant();
        if (await db.OrganizationRoles.IgnoreQueryFilters()
                .AnyAsync(x => x.OrganizationId == organizationId && x.Code == code, cancellationToken))
        {
            return Conflict("A role with this code already exists in the organization.");
        }

        var permissions = request.Permissions
            .Select(x => x.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        if (permissions.Length != request.Permissions.Count || permissions.Any(x => !AllowedPermissions.Contains(x)))
        {
            return BadRequest("One or more permissions are invalid or duplicated.");
        }

        organizationContext.SetOrganization(organizationId);
        var role = new OrganizationRole
        {
            OrganizationId = organizationId,
            Code = code,
            Name = request.Name.Trim(),
            Permissions = permissions.Select(permission => new OrganizationRolePermission
            {
                OrganizationId = organizationId,
                PermissionCode = permission
            }).ToList()
        };
        db.OrganizationRoles.Add(role);
        await db.SaveChangesAsync(cancellationToken);
        return Ok(role);
    }

    [HttpPost("assignments")]
    public async Task<IActionResult> AssignUser(
        Guid organizationId,
        AssignOrganizationUserRequest request,
        CancellationToken cancellationToken)
    {
        if (!await db.Organizations.AnyAsync(x => x.Id == organizationId, cancellationToken)) return NotFound();

        var user = await db.Users.FirstOrDefaultAsync(x => x.Id == request.UserId, cancellationToken);
        if (user is null || !user.IsActive || !user.EmailConfirmed)
        {
            return NotFound("An active, verified user was not found.");
        }

        var roleExists = await db.OrganizationRoles.IgnoreQueryFilters()
            .AnyAsync(x => x.Id == request.RoleId && x.OrganizationId == organizationId, cancellationToken);
        if (!roleExists) return NotFound("Role was not found in the organization.");

        organizationContext.SetOrganization(organizationId);
        var assignment = await db.OrganizationUserAssignments
            .FirstOrDefaultAsync(x => x.UserId == request.UserId && x.OrganizationId == organizationId, cancellationToken);
        if (assignment is null)
        {
            db.OrganizationUserAssignments.Add(new OrganizationUserAssignment
            {
                UserId = request.UserId,
                OrganizationId = organizationId,
                RoleId = request.RoleId,
                IsActive = true
            });
        }
        else
        {
            assignment.RoleId = request.RoleId;
            assignment.IsActive = true;
        }

        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}
