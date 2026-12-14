using System.Security.Claims;
using Credora.Api.Authorization;

namespace Credora.Api.Branches;

public static class OrganizationBranchAssignment
{
    public static Guid? ForCreate(Guid? requestedBranchId, Guid? assignedBranchId) =>
        requestedBranchId ?? assignedBranchId;

    public static Guid? ForUpdate(
        Guid? requestedBranchId,
        Guid? existingBranchId,
        Guid? assignedBranchId) =>
        requestedBranchId ?? existingBranchId ?? assignedBranchId;

    public static bool CanSelect(
        Guid? requestedBranchId,
        Guid? assignedBranchId,
        ClaimsPrincipal? user,
        Guid? existingBranchId = null) =>
        !requestedBranchId.HasValue ||
        requestedBranchId == assignedBranchId ||
        requestedBranchId == existingBranchId ||
        !assignedBranchId.HasValue ||
        user?.HasClaim("permission", PermissionCodes.BranchManage) == true;

    public static bool TryResolveFilter(
        Guid? requestedBranchId,
        bool includeAllBranches,
        Guid? assignedBranchId,
        ClaimsPrincipal? user,
        out Guid? branchId)
    {
        var canManageBranches = user?.HasClaim("permission", PermissionCodes.BranchManage) == true;
        if ((includeAllBranches && (requestedBranchId.HasValue || !canManageBranches)) ||
            !CanSelect(requestedBranchId, assignedBranchId, user))
        {
            branchId = null;
            return false;
        }

        branchId = requestedBranchId ??
            (includeAllBranches || canManageBranches && !assignedBranchId.HasValue
                ? null
                : assignedBranchId);
        return true;
    }
}
