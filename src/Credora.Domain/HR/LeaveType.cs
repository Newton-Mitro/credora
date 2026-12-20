using Credora.Domain.Common;

namespace Credora.Domain.HR;

public sealed class LeaveType : OrganizationScopedEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsPaid { get; set; }
    public bool TracksBalance { get; set; } = true;
    public decimal AnnualEntitlementDays { get; set; }
    public decimal CarryoverCapDays { get; set; }
    public bool IsActive { get; set; } = true;
}
