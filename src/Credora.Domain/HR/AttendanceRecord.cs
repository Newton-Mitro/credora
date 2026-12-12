using Credora.Domain.Common;

namespace Credora.Domain.HR;

public enum AttendanceStatus
{
    Present,
    Late,
    Absent,
    Leave,
    Holiday
}

public sealed class AttendanceRecord : OrganizationScopedEntity
{
    public Guid EmployeeId { get; set; }
    public DateOnly WorkDate { get; set; }
    public AttendanceStatus Status { get; set; }
    public string? Notes { get; set; }
    public Employee? Employee { get; set; }
}
