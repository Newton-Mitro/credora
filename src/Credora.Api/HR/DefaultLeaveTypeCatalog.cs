using Credora.Domain.HR;

namespace Credora.Api.HR;

public static class DefaultLeaveTypeCatalog
{
    public static List<LeaveType> CreateForOrganization(Guid organizationId) =>
    [
        new()
        {
            OrganizationId = organizationId,
            Code = "ANNUAL",
            Name = "Annual leave",
            IsPaid = true,
            TracksBalance = true,
            AnnualEntitlementDays = 0,
            CarryoverCapDays = 0,
            IsActive = false
        },
        new()
        {
            OrganizationId = organizationId,
            Code = "SICK",
            Name = "Sick leave",
            IsPaid = true,
            TracksBalance = true,
            AnnualEntitlementDays = 0,
            CarryoverCapDays = 0,
            IsActive = false
        },
        new()
        {
            OrganizationId = organizationId,
            Code = "UNPAID",
            Name = "Unpaid leave",
            IsPaid = false,
            TracksBalance = false,
            AnnualEntitlementDays = 0,
            CarryoverCapDays = 0,
            IsActive = true
        }
    ];
}
