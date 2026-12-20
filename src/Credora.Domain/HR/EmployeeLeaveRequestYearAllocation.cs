using Credora.Domain.Common;

namespace Credora.Domain.HR;

public sealed class EmployeeLeaveRequestYearAllocation : OrganizationScopedEntity
{
    public Guid LeaveRequestId { get; set; }
    public int LeaveYear { get; set; }
    public decimal DaysRequested { get; set; }
}
