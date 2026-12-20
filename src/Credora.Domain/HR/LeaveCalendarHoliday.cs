using Credora.Domain.Common;

namespace Credora.Domain.HR;

public sealed class LeaveCalendarHoliday : OrganizationScopedEntity
{
    public DateOnly Date { get; set; }
    public string Name { get; set; } = string.Empty;
}
