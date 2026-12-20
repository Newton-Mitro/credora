using Credora.Domain.Common;

namespace Credora.Domain.HR;

public sealed class OrganizationLeaveCalendar : OrganizationScopedEntity
{
    public int WorkingDaysMask { get; set; } = 31;
}
