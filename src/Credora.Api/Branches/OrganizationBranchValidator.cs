using Credora.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Credora.Api.Branches;

public static class OrganizationBranchValidator
{
    public static async Task<bool> IsValidAsync(
        CredoraDbContext db,
        Guid? branchId,
        CancellationToken cancellationToken)
    {
        return !branchId.HasValue ||
               await db.Branches.AnyAsync(
                   x => x.Id == branchId.Value,
                   cancellationToken);
    }
}
