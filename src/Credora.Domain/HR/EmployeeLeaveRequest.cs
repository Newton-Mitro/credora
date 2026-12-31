using Credora.Domain.Common;

namespace Credora.Domain.HR;

public enum EmployeeLeaveRequestStatus
{
    Submitted,
    Approved,
    Rejected,
    Withdrawn
}

public sealed class EmployeeLeaveRequest : OrganizationScopedEntity
{
    public Guid EmployeeId { get; set; }
    public Guid LeaveTypeId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public bool IsHalfDay { get; set; }
    public decimal DaysRequested { get; set; }
    public string Reason { get; set; } = string.Empty;
    public EmployeeLeaveRequestStatus Status { get; set; } = EmployeeLeaveRequestStatus.Submitted;
    public Guid SubmittedById { get; set; }
    public DateTimeOffset SubmittedAt { get; set; } = DateTimeOffset.UtcNow;
    public Guid? ResolvedById { get; set; }
    public DateTimeOffset? ResolvedAt { get; set; }
    public string? ResolutionNotes { get; set; }
    public Employee? Employee { get; set; }
    public LeaveType? LeaveType { get; set; }
}
