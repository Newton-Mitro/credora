using Credora.Api.Contracts;
using Credora.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Credora.Api.Authorization;

public static class OrganizationStaffSeatCapacity
{
    public static async Task<bool> LockOrganizationRowAsync(
        CredoraDbContext db,
        Guid organizationId,
        CancellationToken cancellationToken)
    {
        var organization = await db.Organizations
            .FromSqlInterpolated($"SELECT * FROM organizations WHERE \"Id\" = {organizationId} FOR UPDATE")
            .AsNoTracking()
            .SingleOrDefaultAsync(cancellationToken);
        return organization is not null;
    }

    public static async Task<OrganizationStaffSeatCapacityResponse?> GetAsync(
        CredoraDbContext db,
        Guid organizationId,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var organization = await db.Organizations.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == organizationId, cancellationToken);
        if (organization is null) return null;

        var activeAssignments = await db.OrganizationUserAssignments.IgnoreQueryFilters()
            .CountAsync(x =>
                x.OrganizationId == organizationId &&
                x.IsActive &&
                x.User.IsActive &&
                x.User.EmailConfirmed,
                cancellationToken);
        var pendingInvitations = await db.OrganizationInvitations.IgnoreQueryFilters()
            .CountAsync(x =>
                x.OrganizationId == organizationId &&
                x.AcceptedAt == null &&
                x.RevokedAt == null &&
                x.ExpiresAt > now,
                cancellationToken);
        var occupiedSeats = activeAssignments + pendingInvitations;

        return new OrganizationStaffSeatCapacityResponse(
            organization.StaffSeatLimit,
            occupiedSeats,
            Math.Max(0, organization.StaffSeatLimit - occupiedSeats));
    }
}
