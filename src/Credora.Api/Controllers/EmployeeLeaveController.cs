using Credora.Api.Authorization;
using Credora.Api.Contracts;
using Credora.Application.Abstractions;
using Credora.Domain.HR;
using Credora.Domain.Notifications;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net.Mail;

namespace Credora.Api.Controllers;

[ApiController]
[Route("api/v1/hr/leaves")]
[Authorize(Policy = PermissionCodes.HRLeaveAccess)]
public sealed class EmployeeLeaveController(
    CredoraDbContext db,
    IOrganizationContext organization,
    ICurrentActorContext actor) : ControllerBase
{
    [HttpGet("types")]
    public async Task<ActionResult<IReadOnlyList<LeaveTypeResponse>>> LeaveTypes(CancellationToken cancellationToken)
    {
        var query = db.LeaveTypes.AsNoTracking();
        if (!CanManageLeave()) query = query.Where(x => x.IsActive);
        var types = await query.OrderBy(x => x.Name).ToListAsync(cancellationToken);
        return Ok(types.Select(ToResponse).ToList());
    }

    [HttpPost("types")]
    [Authorize(Policy = PermissionCodes.HRLeaveManage)]
    public async Task<ActionResult<LeaveTypeResponse>> CreateLeaveType(
        SaveLeaveTypeRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!TryNormalizeLeaveType(request, out var code, out var name, out var validationError))
            return BadRequest(validationError);
        if (await db.LeaveTypes.AnyAsync(x => x.Code == code, cancellationToken))
            return Conflict("A leave type with this code already exists.");

        var type = new LeaveType
        {
            OrganizationId = organization.OrganizationId.Value,
            Code = code,
            Name = name,
            IsPaid = request.IsPaid,
            TracksBalance = request.TracksBalance,
            AnnualEntitlementDays = request.AnnualEntitlementDays,
            CarryoverCapDays = request.CarryoverCapDays,
            IsActive = request.IsActive
        };
        db.LeaveTypes.Add(type);
        await db.SaveChangesAsync(cancellationToken);
        return Ok(ToResponse(type));
    }

    [HttpPut("types/{id:guid}")]
    [Authorize(Policy = PermissionCodes.HRLeaveManage)]
    public async Task<ActionResult<LeaveTypeResponse>> UpdateLeaveType(
        Guid id,
        SaveLeaveTypeRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!TryNormalizeLeaveType(request, out var code, out var name, out var validationError))
            return BadRequest(validationError);
        var type = await db.LeaveTypes.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (type is null) return NotFound();
        if (await db.LeaveTypes.AnyAsync(x => x.Id != id && x.Code == code, cancellationToken))
            return Conflict("A leave type with this code already exists.");

        type.Code = code;
        type.Name = name;
        type.IsPaid = request.IsPaid;
        type.TracksBalance = request.TracksBalance;
        type.AnnualEntitlementDays = request.AnnualEntitlementDays;
        type.CarryoverCapDays = request.CarryoverCapDays;
        type.IsActive = request.IsActive;
        await db.SaveChangesAsync(cancellationToken);
        return Ok(ToResponse(type));
    }

    [HttpGet("employees")]
    public async Task<ActionResult<IReadOnlyList<EmployeeLeaveOptionResponse>>> Employees(
        CancellationToken cancellationToken)
    {
        if (!CanReadAllLeave()) return Forbid();
        var employees = await db.Employees.AsNoTracking()
            .Where(x => x.Status != EmployeeStatus.Separated)
            .OrderBy(x => x.DisplayName)
            .Select(x => new EmployeeLeaveOptionResponse(x.Id, x.EmployeeNumber, x.DisplayName))
            .ToListAsync(cancellationToken);
        return Ok(employees);
    }

    [HttpGet("calendar")]
    public async Task<ActionResult<LeaveCalendarResponse>> Calendar(CancellationToken cancellationToken)
    {
        var calendar = await db.OrganizationLeaveCalendars.AsNoTracking()
            .SingleOrDefaultAsync(cancellationToken);
        var holidays = await db.LeaveCalendarHolidays.AsNoTracking()
            .OrderBy(x => x.Date)
            .Select(x => new LeaveCalendarHolidayResponse(x.Id, x.Date, x.Name))
            .ToListAsync(cancellationToken);
        return Ok(new LeaveCalendarResponse(calendar?.WorkingDaysMask ?? 31, holidays));
    }

    [HttpGet("team-calendar")]
    public async Task<ActionResult<IReadOnlyList<EmployeeTeamLeaveCalendarEntryResponse>>> TeamCalendar(
        [FromQuery] int? year,
        [FromQuery] int? month,
        CancellationToken cancellationToken)
    {
        var selectedYear = year ?? DateTime.UtcNow.Year;
        var selectedMonth = month ?? DateTime.UtcNow.Month;
        if (selectedYear is < 1900 or > 9998 || selectedMonth is < 1 or > 12)
            return BadRequest("Choose a valid calendar month.");

        var startDate = new DateOnly(selectedYear, selectedMonth, 1);
        var endDate = startDate.AddMonths(1).AddDays(-1);
        var entries = await db.EmployeeLeaveRequests.AsNoTracking()
            .Where(x => x.Status == EmployeeLeaveRequestStatus.Approved &&
                        x.StartDate <= endDate &&
                        x.EndDate >= startDate)
            .OrderBy(x => x.StartDate)
            .ThenBy(x => x.Employee!.DisplayName)
            .Select(x => new EmployeeTeamLeaveCalendarEntryResponse(
                x.Id,
                x.Employee!.DisplayName,
                x.LeaveType!.Name,
                x.StartDate,
                x.EndDate,
                x.DaysRequested,
                x.IsHalfDay))
            .ToListAsync(cancellationToken);
        return Ok(entries);
    }

    [HttpPut("calendar")]
    [Authorize(Policy = PermissionCodes.HRLeaveManage)]
    public async Task<ActionResult<LeaveCalendarResponse>> SaveCalendar(
        SaveLeaveCalendarRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (request.WorkingDaysMask is <= 0 or > 127)
            return BadRequest("Select at least one working day.");
        var calendar = await db.OrganizationLeaveCalendars.SingleOrDefaultAsync(cancellationToken);
        if (calendar is null)
        {
            calendar = new OrganizationLeaveCalendar
            {
                OrganizationId = organization.OrganizationId.Value,
                WorkingDaysMask = request.WorkingDaysMask
            };
            db.OrganizationLeaveCalendars.Add(calendar);
        }
        else
        {
            calendar.WorkingDaysMask = request.WorkingDaysMask;
        }
        await db.SaveChangesAsync(cancellationToken);
        return await Calendar(cancellationToken);
    }

    [HttpPost("calendar/holidays")]
    [Authorize(Policy = PermissionCodes.HRLeaveManage)]
    public async Task<ActionResult<LeaveCalendarHolidayResponse>> AddHoliday(
        CreateLeaveCalendarHolidayRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        var name = Normalize(request.Name);
        if (name is null || name.Length > 100)
            return BadRequest("Holiday name is required and must be at most 100 characters.");
        if (await db.LeaveCalendarHolidays.AnyAsync(x => x.Date == request.Date, cancellationToken))
            return Conflict("A holiday is already configured for this date.");

        var holiday = new LeaveCalendarHoliday
        {
            OrganizationId = organization.OrganizationId.Value,
            Date = request.Date,
            Name = name
        };
        db.LeaveCalendarHolidays.Add(holiday);
        await db.SaveChangesAsync(cancellationToken);
        return Ok(new LeaveCalendarHolidayResponse(holiday.Id, holiday.Date, holiday.Name));
    }

    [HttpDelete("calendar/holidays/{id:guid}")]
    [Authorize(Policy = PermissionCodes.HRLeaveManage)]
    public async Task<IActionResult> RemoveHoliday(Guid id, CancellationToken cancellationToken)
    {
        var holiday = await db.LeaveCalendarHolidays.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (holiday is null) return NotFound();
        db.LeaveCalendarHolidays.Remove(holiday);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("requests")]
    public async Task<ActionResult<IReadOnlyList<EmployeeLeaveRequestResponse>>> Requests(
        CancellationToken cancellationToken)
    {
        var query = db.EmployeeLeaveRequests.AsNoTracking()
            .Include(x => x.Employee)
            .Include(x => x.LeaveType)
            .AsQueryable();
        if (!CanReadAllLeave())
        {
            if (!actor.UserId.HasValue) return Unauthorized();
            query = query.Where(x => x.Employee!.UserId == actor.UserId.Value);
        }

        var requests = await query
            .OrderByDescending(x => x.SubmittedAt)
            .Take(500)
            .ToListAsync(cancellationToken);
        return Ok(requests.Select(request => ToResponse(request)).ToList());
    }

    [HttpGet("balances")]
    public async Task<ActionResult<IReadOnlyList<EmployeeLeaveBalanceResponse>>> Balances(
        [FromQuery] Guid? employeeId,
        [FromQuery] int? year,
        CancellationToken cancellationToken)
    {
        if (year is < 1900 or > 9998) return BadRequest("Choose a valid leave year.");
        var employee = await ResolveEmployeeForRead(employeeId, cancellationToken);
        if (employee.Result is not null) return employee.Result;
        var selectedEmployee = employee.Value!;
        var targetYear = year ?? DateTime.UtcNow.Year;
        var types = await db.LeaveTypes.AsNoTracking().OrderBy(x => x.Name).ToListAsync(cancellationToken);
        var responses = new List<EmployeeLeaveBalanceResponse>();
        var currentYear = DateTime.UtcNow.Year;
        var accruedMonths = targetYear < currentYear ? 12 : targetYear > currentYear ? 12 : DateTime.UtcNow.Month;
        foreach (var type in types)
        {
            var allocations = await LoadAllocations(selectedEmployee.Id, type.Id, cancellationToken);
            responses.Add(ToBalance(selectedEmployee, type, allocations, targetYear, accruedMonths));
        }
        return Ok(responses);
    }

    [HttpPost("requests")]
    [Authorize(Policy = PermissionCodes.HRLeaveSubmit)]
    public async Task<ActionResult<EmployeeLeaveRequestResponse>> SubmitRequest(
        CreateEmployeeLeaveRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (request.EndDate < request.StartDate)
            return BadRequest("The end date must be on or after the start date.");
        if (request.IsHalfDay && request.StartDate != request.EndDate)
            return BadRequest("A half-day request must be for a single date.");
        if (request.EndDate.DayNumber - request.StartDate.DayNumber > 3660)
            return BadRequest("A leave request cannot exceed ten years.");
        var reason = Normalize(request.Reason);
        if (reason is null || reason.Length > 1000)
            return BadRequest("A reason is required and must be at most 1000 characters.");

        var canSubmitForOthers = HasPermission(PermissionCodes.HRLeaveManage);
        Employee? employee;
        if (canSubmitForOthers && request.EmployeeId.HasValue)
        {
            employee = await db.Employees.SingleOrDefaultAsync(
                x => x.Id == request.EmployeeId && x.Status != EmployeeStatus.Separated,
                cancellationToken);
        }
        else
        {
            employee = await db.Employees.SingleOrDefaultAsync(
                x => x.UserId == actor.UserId && x.Status != EmployeeStatus.Separated,
                cancellationToken);
            if (request.EmployeeId.HasValue && employee?.Id != request.EmployeeId.Value)
                return Forbid();
        }
        if (employee is null)
            return Conflict("No active employee record is linked to this account.");

        var leaveType = await db.LeaveTypes.SingleOrDefaultAsync(
            x => x.Id == request.LeaveTypeId && x.IsActive,
            cancellationToken);
        if (leaveType is null) return BadRequest("Choose an active leave type.");

        var calendar = await db.OrganizationLeaveCalendars.AsNoTracking()
            .SingleOrDefaultAsync(cancellationToken);
        var workingDaysMask = calendar?.WorkingDaysMask ?? 31;
        var holidays = await db.LeaveCalendarHolidays.AsNoTracking()
            .Where(x => x.Date >= request.StartDate && x.Date <= request.EndDate)
            .Select(x => x.Date)
            .ToListAsync(cancellationToken);
        var allocationsByYear = CountWorkingDaysByYear(
            request.StartDate,
            request.EndDate,
            workingDaysMask,
            holidays.ToHashSet(),
            request.IsHalfDay);
        var daysRequested = allocationsByYear.Values.Sum();
        if (daysRequested <= 0)
            return BadRequest("The selected period contains no working days.");

        var existingAllocations = leaveType.TracksBalance
            ? await LoadAllocations(employee.Id, leaveType.Id, cancellationToken)
            : [];
        if (leaveType.TracksBalance)
        {
            foreach (var allocation in allocationsByYear)
            {
                var monthsAccrued = AccrualMonthForRequest(request.StartDate, allocation.Key);
                var balance = CalculateBalance(
                    employee,
                    leaveType,
                    existingAllocations,
                    allocation.Key,
                    monthsAccrued,
                    null);
                if (balance.AvailableDays < allocation.Value)
                    return Conflict($"Insufficient {leaveType.Name} leave balance for {allocation.Key}.");
            }
        }

        var leaveRequest = new EmployeeLeaveRequest
        {
            OrganizationId = organization.OrganizationId.Value,
            EmployeeId = employee.Id,
            LeaveTypeId = leaveType.Id,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            IsHalfDay = request.IsHalfDay,
            DaysRequested = daysRequested,
            Reason = reason,
            Status = EmployeeLeaveRequestStatus.Submitted,
            SubmittedById = actor.UserId.Value,
            SubmittedAt = DateTimeOffset.UtcNow
        };
        db.EmployeeLeaveRequests.Add(leaveRequest);
        db.EmployeeLeaveRequestYearAllocations.AddRange(allocationsByYear.Select(allocation =>
            new EmployeeLeaveRequestYearAllocation
            {
                OrganizationId = organization.OrganizationId.Value,
                LeaveRequestId = leaveRequest.Id,
                LeaveYear = allocation.Key,
                DaysRequested = allocation.Value
            }));
        var notificationWarning = await QueueApproverNotificationsAsync(leaveRequest, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        leaveRequest.Employee = employee;
        leaveRequest.LeaveType = leaveType;
        return Ok(ToResponse(leaveRequest, notificationWarning));
    }

    [HttpPost("requests/{id:guid}/approve")]
    [Authorize(Policy = PermissionCodes.HRLeaveApprove)]
    public async Task<ActionResult<EmployeeLeaveRequestResponse>> ApproveRequest(
        Guid id,
        ResolveEmployeeLeaveRequest request,
        CancellationToken cancellationToken)
    {
        if (!actor.UserId.HasValue) return Unauthorized();
        var notes = Normalize(request.Notes);
        if (notes?.Length > 500)
            return BadRequest("Review notes must be at most 500 characters.");
        var leaveRequest = await FindRequest(id, cancellationToken);
        if (leaveRequest is null) return NotFound();
        if (leaveRequest.Status != EmployeeLeaveRequestStatus.Submitted)
            return Conflict("Only a submitted leave request can be approved.");
        if (leaveRequest.SubmittedById == actor.UserId.Value)
            return Conflict("The submitter cannot approve their own leave request.");

        if (leaveRequest.LeaveType!.TracksBalance)
        {
            var allocations = await LoadAllocations(
                leaveRequest.EmployeeId,
                leaveRequest.LeaveTypeId,
                cancellationToken);
            foreach (var allocation in allocations.Where(x => x.RequestId == id))
            {
                var monthsAccrued = AccrualMonthForRequest(leaveRequest.StartDate, allocation.Year);
                var balance = CalculateBalance(
                    leaveRequest.Employee!,
                    leaveRequest.LeaveType,
                    allocations,
                    allocation.Year,
                    monthsAccrued,
                    id);
                if (balance.AvailableDays < allocation.DaysRequested)
                    return Conflict($"Insufficient {leaveRequest.LeaveType.Name} leave balance for {allocation.Year}.");
            }
        }

        leaveRequest.Status = EmployeeLeaveRequestStatus.Approved;
        leaveRequest.ResolvedById = actor.UserId.Value;
        leaveRequest.ResolvedAt = DateTimeOffset.UtcNow;
        leaveRequest.ResolutionNotes = notes;
        var notificationWarning = await QueueEmployeeNotificationAsync(leaveRequest, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return Ok(ToResponse(leaveRequest, notificationWarning));
    }

    [HttpPost("requests/{id:guid}/reject")]
    [Authorize(Policy = PermissionCodes.HRLeaveApprove)]
    public async Task<ActionResult<EmployeeLeaveRequestResponse>> RejectRequest(
        Guid id,
        ResolveEmployeeLeaveRequest request,
        CancellationToken cancellationToken)
    {
        if (!actor.UserId.HasValue) return Unauthorized();
        var notes = Normalize(request.Notes);
        if (notes is null || notes.Length > 500)
            return BadRequest("A rejection reason is required and must be at most 500 characters.");
        var leaveRequest = await FindRequest(id, cancellationToken);
        if (leaveRequest is null) return NotFound();
        if (leaveRequest.Status != EmployeeLeaveRequestStatus.Submitted)
            return Conflict("Only a submitted leave request can be rejected.");
        if (leaveRequest.SubmittedById == actor.UserId.Value)
            return Conflict("The submitter cannot reject their own leave request.");

        leaveRequest.Status = EmployeeLeaveRequestStatus.Rejected;
        leaveRequest.ResolvedById = actor.UserId.Value;
        leaveRequest.ResolvedAt = DateTimeOffset.UtcNow;
        leaveRequest.ResolutionNotes = notes;
        var notificationWarning = await QueueEmployeeNotificationAsync(leaveRequest, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return Ok(ToResponse(leaveRequest, notificationWarning));
    }

    [HttpPost("requests/{id:guid}/withdraw")]
    [Authorize(Policy = PermissionCodes.HRLeaveSubmit)]
    public async Task<ActionResult<EmployeeLeaveRequestResponse>> WithdrawRequest(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (!actor.UserId.HasValue) return Unauthorized();
        var leaveRequest = await FindRequest(id, cancellationToken);
        if (leaveRequest is null) return NotFound();
        if (leaveRequest.Status != EmployeeLeaveRequestStatus.Submitted)
            return Conflict("Only a submitted leave request can be withdrawn.");
        if (leaveRequest.SubmittedById != actor.UserId.Value ||
            leaveRequest.Employee?.UserId != actor.UserId.Value)
            return Forbid();

        leaveRequest.Status = EmployeeLeaveRequestStatus.Withdrawn;
        leaveRequest.ResolvedById = actor.UserId.Value;
        leaveRequest.ResolvedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return Ok(ToResponse(leaveRequest));
    }

    private async Task<ActionResult<Employee>> ResolveEmployeeForRead(
        Guid? employeeId,
        CancellationToken cancellationToken)
    {
        if (CanReadAllLeave())
        {
            if (!employeeId.HasValue) return BadRequest("Select an employee to view leave balances.");
            var selected = await db.Employees.SingleOrDefaultAsync(x => x.Id == employeeId, cancellationToken);
            return selected is null ? NotFound("Employee not found.") : selected;
        }
        if (!actor.UserId.HasValue) return Unauthorized();
        var own = await db.Employees.SingleOrDefaultAsync(x => x.UserId == actor.UserId, cancellationToken);
        if (own is null) return Conflict("No employee record is linked to this account.");
        if (employeeId.HasValue && employeeId.Value != own.Id) return Forbid();
        return own;
    }

    private async Task<EmployeeLeaveRequest?> FindRequest(Guid id, CancellationToken cancellationToken) =>
        await db.EmployeeLeaveRequests
            .Include(x => x.Employee)
            .Include(x => x.LeaveType)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    private async Task<string?> QueueApproverNotificationsAsync(
        EmployeeLeaveRequest leaveRequest,
        CancellationToken cancellationToken)
    {
        var organizationId = organization.OrganizationId!.Value;
        var approverEmails = await db.OrganizationUserAssignments.IgnoreQueryFilters()
            .AsNoTracking()
            .Where(assignment =>
                assignment.OrganizationId == organizationId &&
                assignment.IsActive &&
                assignment.UserId != actor.UserId &&
                assignment.Role.OrganizationId == organizationId &&
                assignment.User.IsActive &&
                assignment.User.EmailConfirmed &&
                (assignment.Role.Permissions.Any(permission =>
                     permission.PermissionCode == PermissionCodes.HRLeaveApprove) ||
                 assignment.RoleAssignments.Any(roleAssignment =>
                     roleAssignment.Role.Permissions.Any(permission =>
                         permission.PermissionCode == PermissionCodes.HRLeaveApprove))))
            .Select(assignment => assignment.User.Email)
            .ToListAsync(cancellationToken);
        var recipients = NormalizeEmailRecipients(approverEmails);
        if (recipients.Count == 0)
            return "No active leave approver with a confirmed email address is available; approvers were not notified.";

        var dates = FormatLeaveDates(leaveRequest);
        foreach (var recipient in recipients)
        {
            db.NotificationMessages.Add(NewLeaveNotification(
                recipient,
                "New employee leave request",
                $"{leaveRequest.Employee!.DisplayName} submitted {leaveRequest.LeaveType!.Name} leave for {dates}."));
        }
        return null;
    }

    private async Task<string?> QueueEmployeeNotificationAsync(
        EmployeeLeaveRequest leaveRequest,
        CancellationToken cancellationToken)
    {
        var email = leaveRequest.Employee!.Email;
        if (leaveRequest.Employee.UserId.HasValue)
        {
            var accountEmail = await db.Users.AsNoTracking()
                .Where(user => user.Id == leaveRequest.Employee.UserId.Value && user.IsActive)
                .Select(user => user.Email)
                .SingleOrDefaultAsync(cancellationToken);
            if (!string.IsNullOrWhiteSpace(accountEmail))
                email = accountEmail;
        }

        var recipients = NormalizeEmailRecipients([email]);
        if (recipients.Count == 0)
            return "The employee has no valid email address; the leave decision was not emailed.";

        var status = leaveRequest.Status == EmployeeLeaveRequestStatus.Approved ? "approved" : "rejected";
        var dates = FormatLeaveDates(leaveRequest);
        db.NotificationMessages.Add(NewLeaveNotification(
            recipients[0],
            $"Employee leave request {status}",
            $"Your {leaveRequest.LeaveType!.Name} leave request for {dates} was {status}."));
        return null;
    }

    private NotificationMessage NewLeaveNotification(string recipient, string subject, string body) => new()
    {
        OrganizationId = organization.OrganizationId!.Value,
        Channel = NotificationChannel.Email,
        Recipient = recipient,
        Subject = subject,
        Body = body,
        Status = NotificationDeliveryStatus.Pending,
        NextAttemptAt = DateTimeOffset.UtcNow,
        IdempotencyKey = Guid.NewGuid(),
        CreatedById = actor.UserId!.Value
    };

    private static List<string> NormalizeEmailRecipients(IEnumerable<string?> addresses) =>
        addresses
            .Where(address => !string.IsNullOrWhiteSpace(address))
            .Select(address => address!.Trim())
            .Where(address => MailAddress.TryCreate(address, out _))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

    private static string FormatLeaveDates(EmployeeLeaveRequest leaveRequest)
    {
        var dates = leaveRequest.StartDate == leaveRequest.EndDate
            ? leaveRequest.StartDate.ToString("yyyy-MM-dd")
            : $"{leaveRequest.StartDate:yyyy-MM-dd} to {leaveRequest.EndDate:yyyy-MM-dd}";
        return leaveRequest.IsHalfDay ? $"{dates} (half-day)" : dates;
    }

    private async Task<List<LeaveAllocation>> LoadAllocations(
        Guid employeeId,
        Guid leaveTypeId,
        CancellationToken cancellationToken)
    {
        return await (
            from allocation in db.EmployeeLeaveRequestYearAllocations.AsNoTracking()
            join leaveRequest in db.EmployeeLeaveRequests.AsNoTracking()
                on allocation.LeaveRequestId equals leaveRequest.Id
            where leaveRequest.EmployeeId == employeeId && leaveRequest.LeaveTypeId == leaveTypeId
            select new LeaveAllocation(
                allocation.LeaveRequestId,
                allocation.LeaveYear,
                allocation.DaysRequested,
                leaveRequest.Status)
        ).ToListAsync(cancellationToken);
    }

    private static EmployeeLeaveBalanceResponse ToBalance(
        Employee employee,
        LeaveType type,
        IReadOnlyList<LeaveAllocation> allocations,
        int year,
        int monthsAccrued)
    {
        var balance = CalculateBalance(employee, type, allocations, year, monthsAccrued, null);
        return new EmployeeLeaveBalanceResponse(
            employee.Id,
            employee.EmployeeNumber,
            employee.DisplayName,
            type.Id,
            type.Name,
            type.IsPaid,
            type.TracksBalance,
            year,
            type.AnnualEntitlementDays,
            balance.AccruedDays,
            balance.CarryoverDays,
            balance.ApprovedDays,
            balance.PendingDays,
            balance.AvailableDays);
    }

    private static BalanceSummary CalculateBalance(
        Employee employee,
        LeaveType type,
        IReadOnlyList<LeaveAllocation> allocations,
        int year,
        int monthsAccrued,
        Guid? excludeRequestId)
    {
        if (!type.TracksBalance)
            return new BalanceSummary(0, 0, 0, 0, 0);

        var activeAllocations = allocations
            .Where(x => x.RequestId != excludeRequestId)
            .ToList();
        var accrualStartedOn = DateOnly.FromDateTime(type.CreatedAt.UtcDateTime);
        var earliestYear = Math.Max(employee.JoinedOn?.Year ?? accrualStartedOn.Year, accrualStartedOn.Year);
        var carryover = 0m;
        for (var leaveYear = earliestYear; leaveYear < year; leaveYear++)
        {
            var earned = decimal.Round(
                type.AnnualEntitlementDays * AccruedMonths(employee, type, leaveYear, 12) / 12m,
                2);
            var used = activeAllocations
                .Where(x => x.Year == leaveYear && x.Status is
                    EmployeeLeaveRequestStatus.Approved or EmployeeLeaveRequestStatus.Submitted)
                .Sum(x => x.DaysRequested);
            carryover = Math.Min(type.CarryoverCapDays, Math.Max(0, carryover + earned - used));
        }

        var accruedMonths = AccruedMonths(employee, type, year, monthsAccrued);
        var accrued = decimal.Round(type.AnnualEntitlementDays * accruedMonths / 12m, 2);
        var approvedDays = activeAllocations
            .Where(x => x.Year == year && x.Status == EmployeeLeaveRequestStatus.Approved)
            .Sum(x => x.DaysRequested);
        var pendingDays = activeAllocations
            .Where(x => x.Year == year && x.Status == EmployeeLeaveRequestStatus.Submitted)
            .Sum(x => x.DaysRequested);
        var available = Math.Max(0, carryover + accrued - approvedDays - pendingDays);
        return new BalanceSummary(accrued, carryover, approvedDays, pendingDays, available);
    }

    private static int AccruedMonths(Employee employee, LeaveType type, int year, int throughMonth)
    {
        var accrualStartedOn = DateOnly.FromDateTime(type.CreatedAt.UtcDateTime);
        if (employee.JoinedOn?.Year > year || accrualStartedOn.Year > year) return 0;
        var firstMonth = accrualStartedOn.Year == year ? accrualStartedOn.Month : 1;
        if (employee.JoinedOn?.Year == year)
            firstMonth = Math.Max(firstMonth, employee.JoinedOn.Value.Month);
        return Math.Clamp(throughMonth - firstMonth + 1, 0, 12);
    }

    private static int AccrualMonthForRequest(DateOnly startDate, int allocationYear)
    {
        if (allocationYear < DateTime.UtcNow.Year) return 12;
        if (allocationYear > startDate.Year) return 1;
        return startDate.Month;
    }

    private static Dictionary<int, decimal> CountWorkingDaysByYear(
        DateOnly start,
        DateOnly end,
        int workingDaysMask,
        HashSet<DateOnly> holidays,
        bool isHalfDay = false)
    {
        var daysByYear = new Dictionary<int, decimal>();
        for (var date = start; ; date = date.AddDays(1))
        {
            var mondayFirstDayIndex = ((int)date.DayOfWeek + 6) % 7;
            if ((workingDaysMask & (1 << mondayFirstDayIndex)) != 0 && !holidays.Contains(date))
                daysByYear[date.Year] = daysByYear.GetValueOrDefault(date.Year) +
                    (isHalfDay ? 0.5m : 1m);
            if (date == end) break;
        }
        return daysByYear;
    }

    private static bool TryNormalizeLeaveType(
        SaveLeaveTypeRequest request,
        out string code,
        out string name,
        out string error)
    {
        code = request.Code.Trim().ToUpperInvariant();
        name = request.Name.Trim();
        error = string.Empty;
        if (code.Length is < 2 or > 30 ||
            !code.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_'))
            error = "Leave type code must be 2–30 letters, numbers, dashes, or underscores.";
        else if (name.Length is < 2 or > 100)
            error = "Leave type name must be 2–100 characters.";
        else if (request.AnnualEntitlementDays is < 0 or > 365 ||
                 request.CarryoverCapDays is < 0 or > 365)
            error = "Annual entitlement and carryover cap must be between 0 and 365 days.";
        else if (request.TracksBalance && request.AnnualEntitlementDays <= 0)
            error = "A leave type that tracks balance must have a positive annual entitlement.";
        else if (!request.TracksBalance && request.CarryoverCapDays != 0)
            error = "A leave type without balance tracking cannot have a carryover cap.";
        return error.Length == 0;
    }

    private static LeaveTypeResponse ToResponse(LeaveType type) =>
        new(type.Id, type.Code, type.Name, type.IsPaid, type.TracksBalance,
            type.AnnualEntitlementDays, type.CarryoverCapDays, type.IsActive);

    private EmployeeLeaveRequestResponse ToResponse(
        EmployeeLeaveRequest request,
        string? notificationWarning = null) =>
        new(
            request.Id,
            request.EmployeeId,
            request.Employee?.EmployeeNumber ?? string.Empty,
            request.Employee?.DisplayName ?? string.Empty,
            request.LeaveTypeId,
            request.LeaveType?.Name ?? string.Empty,
            request.StartDate,
            request.EndDate,
            request.DaysRequested,
            request.Reason,
            request.Status.ToString(),
            request.SubmittedById,
            request.SubmittedAt,
            request.ResolvedById,
            request.ResolvedAt,
            request.ResolutionNotes,
            request.IsHalfDay,
            notificationWarning,
            request.Status == EmployeeLeaveRequestStatus.Submitted &&
                request.SubmittedById == actor.UserId &&
                request.Employee?.UserId == actor.UserId);

    private bool CanManageLeave() => HasPermission(PermissionCodes.HRLeaveManage);

    private bool CanReadAllLeave() =>
        HasPermission(PermissionCodes.HRLeaveRead) ||
        HasPermission(PermissionCodes.HRLeaveManage) ||
        HasPermission(PermissionCodes.HRLeaveApprove);

    private bool HasPermission(string permission) => User.HasClaim("permission", permission);

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private sealed record LeaveAllocation(
        Guid RequestId,
        int Year,
        decimal DaysRequested,
        EmployeeLeaveRequestStatus Status);

    private sealed record BalanceSummary(
        decimal AccruedDays,
        decimal CarryoverDays,
        decimal ApprovedDays,
        decimal PendingDays,
        decimal AvailableDays);
}
