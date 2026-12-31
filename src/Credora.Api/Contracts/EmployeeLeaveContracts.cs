namespace Credora.Api.Contracts;

public sealed record SaveLeaveTypeRequest(
    string Code,
    string Name,
    bool IsPaid,
    bool TracksBalance,
    decimal AnnualEntitlementDays,
    decimal CarryoverCapDays,
    bool IsActive = true);

public sealed record LeaveTypeResponse(
    Guid Id,
    string Code,
    string Name,
    bool IsPaid,
    bool TracksBalance,
    decimal AnnualEntitlementDays,
    decimal CarryoverCapDays,
    bool IsActive);

public sealed record SaveLeaveCalendarRequest(int WorkingDaysMask);

public sealed record CreateLeaveCalendarHolidayRequest(DateOnly Date, string Name);

public sealed record LeaveCalendarHolidayResponse(Guid Id, DateOnly Date, string Name);

public sealed record LeaveCalendarResponse(
    int WorkingDaysMask,
    IReadOnlyList<LeaveCalendarHolidayResponse> Holidays);

public sealed record CreateEmployeeLeaveRequest(
    Guid? EmployeeId,
    Guid LeaveTypeId,
    DateOnly StartDate,
    DateOnly EndDate,
    string Reason,
    bool IsHalfDay = false);

public sealed record ResolveEmployeeLeaveRequest(string? Notes);

public sealed record EmployeeLeaveRequestResponse(
    Guid Id,
    Guid EmployeeId,
    string EmployeeNumber,
    string EmployeeName,
    Guid LeaveTypeId,
    string LeaveTypeName,
    DateOnly StartDate,
    DateOnly EndDate,
    decimal DaysRequested,
    string Reason,
    string Status,
    Guid SubmittedById,
    DateTimeOffset SubmittedAt,
    Guid? ResolvedById,
    DateTimeOffset? ResolvedAt,
    string? ResolutionNotes,
    bool IsHalfDay = false,
    string? NotificationWarning = null,
    bool CanWithdraw = false);

public sealed record EmployeeTeamLeaveCalendarEntryResponse(
    Guid Id,
    string EmployeeName,
    string LeaveTypeName,
    DateOnly StartDate,
    DateOnly EndDate,
    decimal DaysRequested,
    bool IsHalfDay);

public sealed record EmployeeLeaveOptionResponse(
    Guid Id,
    string EmployeeNumber,
    string DisplayName);

public sealed record EmployeeLeaveBalanceResponse(
    Guid EmployeeId,
    string EmployeeNumber,
    string EmployeeName,
    Guid LeaveTypeId,
    string LeaveTypeName,
    bool IsPaid,
    bool TracksBalance,
    int LeaveYear,
    decimal AnnualEntitlementDays,
    decimal AccruedDays,
    decimal CarryoverDays,
    decimal ApprovedDays,
    decimal PendingDays,
    decimal AvailableDays);
