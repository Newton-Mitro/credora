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
        PermissionCodes.BranchBusinessDaysRead,
        PermissionCodes.BranchBusinessDaysOpen,
        PermissionCodes.BranchBusinessDaysClose,
        PermissionCodes.TellerSessionsRead,
        PermissionCodes.TellerSessionsOpen,
        PermissionCodes.TellerSessionsClose,
        PermissionCodes.TellerSessionsTransfer,
        PermissionCodes.TellerCashTransactionsRecord,
        PermissionCodes.TellerCashTransactionsApprove,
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
        PermissionCodes.DepositAccountRead,
        PermissionCodes.DepositAccountOpen,
        PermissionCodes.DepositAccountApprove,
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
        PermissionCodes.ChartOfAccountsManage,
        PermissionCodes.JournalVouchersRead,
        PermissionCodes.JournalVouchersManage,
        PermissionCodes.JournalVouchersPost,
        PermissionCodes.AccountingPeriodsRead,
        PermissionCodes.AccountingPeriodsManage,
        PermissionCodes.AccountingPeriodsClose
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

        var permissions = NormalizePermissions(request.Permissions);
        if (permissions is null)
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

    [HttpPut("roles/{roleId:guid}")]
    public async Task<ActionResult<OrganizationRole>> UpdateRole(
        Guid organizationId,
        Guid roleId,
        UpdateOrganizationRoleRequest request,
        CancellationToken cancellationToken)
    {
        if (!await db.Organizations.AnyAsync(x => x.Id == organizationId, cancellationToken)) return NotFound();
        var permissions = NormalizePermissions(request.Permissions);
        if (permissions is null)
        {
            return BadRequest("One or more permissions are invalid or duplicated.");
        }
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length is < 2 or > 100)
        {
            return BadRequest("Role name must be between 2 and 100 characters.");
        }

        organizationContext.SetOrganization(organizationId);
        var role = await db.OrganizationRoles
            .Include(x => x.Permissions)
            .SingleOrDefaultAsync(x => x.Id == roleId, cancellationToken);
        if (role is null) return NotFound("Role was not found in the organization.");

        var requestedPermissions = permissions.ToHashSet(StringComparer.Ordinal);
        foreach (var existingPermission in role.Permissions
                     .Where(x => !requestedPermissions.Contains(x.PermissionCode))
                     .ToArray())
        {
            role.Permissions.Remove(existingPermission);
            db.OrganizationRolePermissions.Remove(existingPermission);
        }
        var existingCodes = role.Permissions.Select(x => x.PermissionCode).ToHashSet(StringComparer.Ordinal);
        foreach (var permission in requestedPermissions.Where(x => !existingCodes.Contains(x)))
        {
            role.Permissions.Add(new OrganizationRolePermission
            {
                OrganizationId = organizationId,
                PermissionCode = permission
            });
        }
        role.Name = request.Name.Trim();

        await db.SaveChangesAsync(cancellationToken);
        return Ok(role);
    }

    [HttpGet("assignments")]
    public async Task<ActionResult<IReadOnlyList<OrganizationStaffAssignmentResponse>>> GetAssignments(
        Guid organizationId,
        CancellationToken cancellationToken)
    {
        if (!await db.Organizations.AnyAsync(x => x.Id == organizationId, cancellationToken)) return NotFound();
        organizationContext.SetOrganization(organizationId);

        var assignments = await db.OrganizationUserAssignments.AsNoTracking()
            .Where(x => x.OrganizationId == organizationId)
            .OrderBy(x => x.User.DisplayName)
            .Select(x => new OrganizationStaffAssignmentResponse(
                x.UserId,
                x.User.DisplayName,
                x.User.Email,
                x.RoleId,
                x.Role.Code,
                x.Role.Name,
                x.IsActive,
                x.User.IsActive,
                x.User.EmailConfirmed))
            .ToListAsync(cancellationToken);
        return Ok(assignments);
    }

    [HttpPut("assignments/{userId:guid}")]
    public async Task<ActionResult<OrganizationStaffAssignmentResponse>> UpdateAssignment(
        Guid organizationId,
        Guid userId,
        UpdateOrganizationUserAssignmentRequest request,
        CancellationToken cancellationToken)
    {
        if (!await db.Organizations.AnyAsync(x => x.Id == organizationId, cancellationToken)) return NotFound();
        organizationContext.SetOrganization(organizationId);

        var assignment = await db.OrganizationUserAssignments
            .Include(x => x.User)
            .SingleOrDefaultAsync(
                x => x.UserId == userId && x.OrganizationId == organizationId,
                cancellationToken);
        if (assignment is null) return NotFound("Staff assignment was not found in the organization.");

        var role = await db.OrganizationRoles.SingleOrDefaultAsync(
            x => x.Id == request.RoleId && x.OrganizationId == organizationId,
            cancellationToken);
        if (role is null) return NotFound("Role was not found in the organization.");
        if (request.IsActive && (!assignment.User.IsActive || !assignment.User.EmailConfirmed))
        {
            return Conflict("Only active users with verified email addresses can be given organization access.");
        }

        assignment.RoleId = role.Id;
        assignment.Role = role;
        assignment.IsActive = request.IsActive;
        await db.SaveChangesAsync(cancellationToken);

        return Ok(new OrganizationStaffAssignmentResponse(
            assignment.UserId,
            assignment.User.DisplayName,
            assignment.User.Email,
            role.Id,
            role.Code,
            role.Name,
            assignment.IsActive,
            assignment.User.IsActive,
            assignment.User.EmailConfirmed));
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

    private static string[]? NormalizePermissions(IReadOnlyList<string>? requested)
    {
        if (requested is null || requested.Count == 0 || requested.Any(string.IsNullOrWhiteSpace)) return null;
        var permissions = requested.Select(x => x.Trim()).ToArray();
        return permissions.Distinct(StringComparer.Ordinal).Count() == permissions.Length &&
               permissions.All(AllowedPermissions.Contains)
            ? permissions
            : null;
    }
}
