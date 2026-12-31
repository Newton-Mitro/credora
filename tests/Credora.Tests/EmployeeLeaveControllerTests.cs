using System.Security.Claims;
using Credora.Api.Authorization;
using Credora.Api.Controllers;
using Credora.Api.Contracts;
using Credora.Api.HR;
using Credora.Application.Abstractions;
using Credora.Domain.HR;
using Credora.Domain.Organizations;
using Credora.Infrastructure.Data;
using Credora.Infrastructure.Identity;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Credora.Tests;

public sealed class EmployeeLeaveControllerTests
{
    [Fact]
    public void DefaultLeaveTypeCatalog_ProvidesConfigurablePaidAndActiveUnpaidTypes()
    {
        var organizationId = Guid.NewGuid();

        var types = DefaultLeaveTypeCatalog.CreateForOrganization(organizationId);

        Assert.Equal(["ANNUAL", "SICK", "UNPAID"], types.Select(type => type.Code));
        Assert.All(types, type => Assert.Equal(organizationId, type.OrganizationId));
        Assert.All(types.Where(type => type.Code is "ANNUAL" or "SICK"), type =>
        {
            Assert.True(type.IsPaid);
            Assert.True(type.TracksBalance);
            Assert.False(type.IsActive);
            Assert.Equal(0, type.AnnualEntitlementDays);
        });

        var unpaid = Assert.Single(types, type => type.Code == "UNPAID");
        Assert.False(unpaid.IsPaid);
        Assert.False(unpaid.TracksBalance);
        Assert.True(unpaid.IsActive);
    }

    [Fact]
    public async Task SubmitRequest_ExcludesCalendarHolidayAndPreventsSubmitterApproval()
    {
        var organizationId = Guid.NewGuid();
        var employeeUserId = Guid.NewGuid();
        var organizationContext = new TestOrganizationContext(organizationId, employeeUserId);
        var db = CreateDb(organizationContext);
        var organization = NewOrganization(organizationId);
        var employee = new Employee
        {
            OrganizationId = organizationId,
            EmployeeNumber = "EMP-001",
            DisplayName = "Test Employee",
            UserId = employeeUserId,
            JoinedOn = new DateOnly(DateTime.UtcNow.Year - 1, 1, 1)
        };
        var otherEmployee = new Employee
        {
            OrganizationId = organizationId,
            EmployeeNumber = "EMP-OTHER",
            DisplayName = "Other Employee",
            JoinedOn = new DateOnly(DateTime.UtcNow.Year - 1, 1, 1)
        };
        var leaveType = new LeaveType
        {
            OrganizationId = organizationId,
            Code = "ANNUAL",
            Name = "Annual leave",
            IsPaid = true,
            TracksBalance = true,
            AnnualEntitlementDays = 120,
            CarryoverCapDays = 2,
            IsActive = true
        };
        var startDate = FirstMondayOfJanuary(DateTime.UtcNow.Year + 1);
        var holidayDate = startDate.AddDays(2);
        var holiday = new LeaveCalendarHoliday
        {
            OrganizationId = organizationId,
            Date = holidayDate,
            Name = "Organization holiday"
        };
        db.AddRange(
            organization,
            employee,
            otherEmployee,
            leaveType,
            new OrganizationLeaveCalendar { OrganizationId = organizationId, WorkingDaysMask = 31 },
            holiday);
        await db.SaveChangesAsync();

        var controller = CreateController(db, organizationContext, employeeUserId, PermissionCodes.HRLeaveRequest);
        var requestForOtherEmployee = await controller.SubmitRequest(
            new CreateEmployeeLeaveRequest(
                otherEmployee.Id,
                leaveType.Id,
                startDate,
                startDate.AddDays(4),
                "Not my request"),
            CancellationToken.None);
        Assert.IsType<ForbidResult>(requestForOtherEmployee.Result);

        var result = await controller.SubmitRequest(
            new CreateEmployeeLeaveRequest(
                null,
                leaveType.Id,
                startDate,
                startDate.AddDays(4),
                "Family event"),
            CancellationToken.None);

        var submitted = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<EmployeeLeaveRequestResponse>(submitted.Value);
        Assert.Equal(4, response.DaysRequested);

        var approveAsSubmitter = await controller.ApproveRequest(
            response.Id,
            new ResolveEmployeeLeaveRequest(null),
            CancellationToken.None);
        Assert.IsType<ConflictObjectResult>(approveAsSubmitter.Result);

        var checkerId = Guid.NewGuid();
        organizationContext.UserId = checkerId;
        var checker = CreateController(db, organizationContext, checkerId, PermissionCodes.HRLeaveApprove);
        var approved = await checker.ApproveRequest(
            response.Id,
            new ResolveEmployeeLeaveRequest("Approved"),
            CancellationToken.None);
        Assert.IsType<OkObjectResult>(approved.Result);
        Assert.Equal(EmployeeLeaveRequestStatus.Approved,
            await db.EmployeeLeaveRequests.Where(x => x.Id == response.Id).Select(x => x.Status).SingleAsync());
    }

    [Fact]
    public async Task Balances_AccrueMonthlyAndCarryForwardUpToConfiguredCap()
    {
        var organizationId = Guid.NewGuid();
        var employeeUserId = Guid.NewGuid();
        var organizationContext = new TestOrganizationContext(organizationId, employeeUserId);
        var db = CreateDb(organizationContext);
        var currentYear = DateTime.UtcNow.Year;
        var employee = new Employee
        {
            OrganizationId = organizationId,
            EmployeeNumber = "EMP-002",
            DisplayName = "Balance Employee",
            UserId = employeeUserId,
            JoinedOn = new DateOnly(currentYear - 1, 1, 1)
        };
        var leaveType = new LeaveType
        {
            OrganizationId = organizationId,
            Code = "VACATION",
            Name = "Vacation",
            IsPaid = true,
            TracksBalance = true,
            AnnualEntitlementDays = 24,
            CarryoverCapDays = 5,
            IsActive = true
        };
        var priorRequest = new EmployeeLeaveRequest
        {
            OrganizationId = organizationId,
            EmployeeId = employee.Id,
            LeaveTypeId = leaveType.Id,
            StartDate = new DateOnly(currentYear - 1, 2, 2),
            EndDate = new DateOnly(currentYear - 1, 2, 2),
            DaysRequested = 1,
            Reason = "Prior leave",
            Status = EmployeeLeaveRequestStatus.Approved,
            SubmittedById = employeeUserId
        };
        db.AddRange(
            NewOrganization(organizationId),
            employee,
            leaveType,
            priorRequest,
            new EmployeeLeaveRequestYearAllocation
            {
                OrganizationId = organizationId,
                LeaveRequestId = priorRequest.Id,
                LeaveYear = currentYear - 1,
                DaysRequested = 10
            });
        await db.SaveChangesAsync();
        leaveType.CreatedAt = new DateTimeOffset(currentYear - 1, 1, 1, 0, 0, 0, TimeSpan.Zero);
        await db.SaveChangesAsync();

        var controller = CreateController(db, organizationContext, employeeUserId, PermissionCodes.HRLeaveRequest);
        var result = await controller.Balances(null, currentYear, CancellationToken.None);

        var response = Assert.IsType<OkObjectResult>(result.Result);
        var balance = Assert.Single(Assert.IsAssignableFrom<IReadOnlyList<EmployeeLeaveBalanceResponse>>(response.Value));
        var expectedAccrued = decimal.Round(24m * DateTime.UtcNow.Month / 12m, 2);
        Assert.Equal(5m, balance.CarryoverDays);
        Assert.Equal(expectedAccrued, balance.AccruedDays);
        Assert.Equal(5m + expectedAccrued, balance.AvailableDays);
    }

    [Fact]
    public async Task SubmitRequest_HalfDayUsesHalfBalanceAndRejectsMultiDatePeriod()
    {
        var organizationId = Guid.NewGuid();
        var employeeUserId = Guid.NewGuid();
        var organizationContext = new TestOrganizationContext(organizationId, employeeUserId);
        var db = CreateDb(organizationContext);
        var startDate = FirstMondayOfJanuary(DateTime.UtcNow.Year);
        var employee = new Employee
        {
            OrganizationId = organizationId,
            EmployeeNumber = "EMP-HALF",
            DisplayName = "Half Day Employee",
            UserId = employeeUserId,
            JoinedOn = new DateOnly(DateTime.UtcNow.Year - 1, 1, 1)
        };
        var leaveType = new LeaveType
        {
            OrganizationId = organizationId,
            Code = "ANNUAL",
            Name = "Annual leave",
            IsPaid = true,
            TracksBalance = true,
            AnnualEntitlementDays = 24,
            IsActive = true
        };
        db.AddRange(
            NewOrganization(organizationId),
            employee,
            leaveType,
            new OrganizationLeaveCalendar { OrganizationId = organizationId, WorkingDaysMask = 31 });
        await db.SaveChangesAsync();
        leaveType.CreatedAt = new DateTimeOffset(DateTime.UtcNow.Year, 1, 1, 0, 0, 0, TimeSpan.Zero);
        await db.SaveChangesAsync();

        var controller = CreateController(db, organizationContext, employeeUserId, PermissionCodes.HRLeaveRequest);
        var halfDay = await controller.SubmitRequest(
            new CreateEmployeeLeaveRequest(
                null,
                leaveType.Id,
                startDate,
                startDate,
                "Appointment",
                IsHalfDay: true),
            CancellationToken.None);
        var response = Assert.IsType<EmployeeLeaveRequestResponse>(
            Assert.IsType<OkObjectResult>(halfDay.Result).Value);
        Assert.True(response.IsHalfDay);
        Assert.Equal(0.5m, response.DaysRequested);
        var balance = Assert.Single(await LoadBalance(controller, employee.Id));
        Assert.Equal(0.5m, balance.PendingDays);

        var multiDateHalfDay = await controller.SubmitRequest(
            new CreateEmployeeLeaveRequest(
                null,
                leaveType.Id,
                startDate,
                startDate.AddDays(1),
                "Not supported",
                IsHalfDay: true),
            CancellationToken.None);
        Assert.IsType<BadRequestObjectResult>(multiDateHalfDay.Result);
    }

    [Fact]
    public async Task WithdrawRequest_OnlySubmitterCanWithdrawAndBalanceIsReleased()
    {
        var organizationId = Guid.NewGuid();
        var employeeUserId = Guid.NewGuid();
        var organizationContext = new TestOrganizationContext(organizationId, employeeUserId);
        var db = CreateDb(organizationContext);
        var currentYear = DateTime.UtcNow.Year;
        var startDate = FirstMondayOfJanuary(currentYear);
        var employee = new Employee
        {
            OrganizationId = organizationId,
            EmployeeNumber = "EMP-WITHDRAW",
            DisplayName = "Withdrawal Employee",
            UserId = employeeUserId,
            JoinedOn = new DateOnly(currentYear - 1, 1, 1)
        };
        var leaveType = new LeaveType
        {
            OrganizationId = organizationId,
            Code = "ANNUAL",
            Name = "Annual leave",
            IsPaid = true,
            TracksBalance = true,
            AnnualEntitlementDays = 120,
            IsActive = true,
            CreatedAt = new DateTimeOffset(currentYear, 1, 1, 0, 0, 0, TimeSpan.Zero)
        };
        db.AddRange(
            NewOrganization(organizationId),
            employee,
            leaveType,
            new OrganizationLeaveCalendar { OrganizationId = organizationId, WorkingDaysMask = 31 });
        await db.SaveChangesAsync();
        leaveType.CreatedAt = new DateTimeOffset(currentYear, 1, 1, 0, 0, 0, TimeSpan.Zero);
        await db.SaveChangesAsync();

        var controller = CreateController(db, organizationContext, employeeUserId, PermissionCodes.HRLeaveRequest);
        var submitted = await controller.SubmitRequest(
            new CreateEmployeeLeaveRequest(null, leaveType.Id, startDate, startDate, "Personal"),
            CancellationToken.None);
        var request = Assert.IsType<EmployeeLeaveRequestResponse>(
            Assert.IsType<OkObjectResult>(submitted.Result).Value);
        var pendingBalance = Assert.Single(await LoadBalance(controller, employee.Id));
        Assert.Equal(1m, pendingBalance.PendingDays);

        var otherUserId = Guid.NewGuid();
        organizationContext.UserId = otherUserId;
        var otherUserController = CreateController(db, organizationContext, otherUserId, PermissionCodes.HRLeaveRequest);
        var otherUserWithdrawal = await otherUserController.WithdrawRequest(request.Id, CancellationToken.None);
        Assert.IsType<ForbidResult>(otherUserWithdrawal.Result);

        organizationContext.UserId = employeeUserId;
        var withdrawn = await controller.WithdrawRequest(request.Id, CancellationToken.None);
        var response = Assert.IsType<EmployeeLeaveRequestResponse>(
            Assert.IsType<OkObjectResult>(withdrawn.Result).Value);
        Assert.Equal("Withdrawn", response.Status);
        var releasedBalance = Assert.Single(await LoadBalance(controller, employee.Id));
        Assert.Equal(0m, releasedBalance.PendingDays);
        Assert.Equal(0m, releasedBalance.ApprovedDays);
        Assert.True(releasedBalance.AvailableDays > 0m);
    }

    [Fact]
    public async Task TeamCalendar_ReturnsApprovedEntriesWithoutRequestReasons()
    {
        var organizationId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var organizationContext = new TestOrganizationContext(organizationId, userId);
        var db = CreateDb(organizationContext);
        var date = FirstMondayOfJanuary(DateTime.UtcNow.Year);
        var employee = new Employee
        {
            OrganizationId = organizationId,
            EmployeeNumber = "EMP-CALENDAR",
            DisplayName = "Calendar Employee"
        };
        var leaveType = NewUntrackedLeaveType(organizationId);
        var approved = new EmployeeLeaveRequest
        {
            OrganizationId = organizationId,
            EmployeeId = employee.Id,
            LeaveTypeId = leaveType.Id,
            StartDate = date,
            EndDate = date,
            DaysRequested = 1,
            Reason = "Private reason",
            Status = EmployeeLeaveRequestStatus.Approved
        };
        var submitted = new EmployeeLeaveRequest
        {
            OrganizationId = organizationId,
            EmployeeId = employee.Id,
            LeaveTypeId = leaveType.Id,
            StartDate = date,
            EndDate = date,
            DaysRequested = 1,
            Reason = "Pending reason",
            Status = EmployeeLeaveRequestStatus.Submitted
        };
        db.AddRange(NewOrganization(organizationId), employee, leaveType, approved, submitted);
        await db.SaveChangesAsync();

        var controller = CreateController(db, organizationContext, userId, PermissionCodes.HRLeaveRequest);
        var result = await controller.TeamCalendar(date.Year, date.Month, CancellationToken.None);
        var entries = Assert.IsAssignableFrom<IReadOnlyList<EmployeeTeamLeaveCalendarEntryResponse>>(
            Assert.IsType<OkObjectResult>(result.Result).Value);
        var entry = Assert.Single(entries);
        Assert.Equal(approved.Id, entry.Id);
        Assert.Equal("Calendar Employee", entry.EmployeeName);
        Assert.Equal("Unpaid leave", entry.LeaveTypeName);
    }

    [Fact]
    public async Task SubmitAndResolveRequest_QueuePrivacySafeEmailNotifications()
    {
        var organizationId = Guid.NewGuid();
        var employeeUserId = Guid.NewGuid();
        var approverUserId = Guid.NewGuid();
        var organizationContext = new TestOrganizationContext(organizationId, employeeUserId);
        var db = CreateDb(organizationContext);
        var employeeAccount = new CredoraUser
        {
            Id = employeeUserId,
            UserName = "employee",
            Email = "employee@example.test",
            EmailConfirmed = true,
            DisplayName = "Email Employee"
        };
        var approverAccount = new CredoraUser
        {
            Id = approverUserId,
            UserName = "approver",
            Email = "approver@example.test",
            EmailConfirmed = true,
            DisplayName = "Leave Approver"
        };
        var approverRole = new OrganizationRole
        {
            OrganizationId = organizationId,
            Code = "LEAVE-APPROVER",
            Name = "Leave approver",
            Permissions =
            [
                new OrganizationRolePermission
                {
                    OrganizationId = organizationId,
                    PermissionCode = PermissionCodes.HRLeaveApprove
                }
            ]
        };
        var employee = new Employee
        {
            OrganizationId = organizationId,
            EmployeeNumber = "EMP-EMAIL",
            DisplayName = "Email Employee",
            UserId = employeeUserId
        };
        var leaveType = NewUntrackedLeaveType(organizationId);
        var date = FirstMondayOfJanuary(DateTime.UtcNow.Year);
        db.AddRange(
            NewOrganization(organizationId),
            employeeAccount,
            approverAccount,
            approverRole,
            new OrganizationUserAssignment
            {
                OrganizationId = organizationId,
                UserId = approverUserId,
                RoleId = approverRole.Id,
                User = approverAccount,
                Role = approverRole,
                IsActive = true
            },
            employee,
            leaveType,
            new OrganizationLeaveCalendar { OrganizationId = organizationId, WorkingDaysMask = 31 });
        await db.SaveChangesAsync();

        var submitter = CreateController(db, organizationContext, employeeUserId, PermissionCodes.HRLeaveRequest);
        var submitted = await submitter.SubmitRequest(
            new CreateEmployeeLeaveRequest(null, leaveType.Id, date, date, "Confidential reason"),
            CancellationToken.None);
        var request = Assert.IsType<EmployeeLeaveRequestResponse>(
            Assert.IsType<OkObjectResult>(submitted.Result).Value);
        var approverNotice = await db.NotificationMessages.SingleAsync();
        Assert.Equal("approver@example.test", approverNotice.Recipient);
        Assert.DoesNotContain("Confidential reason", approverNotice.Body);

        organizationContext.UserId = approverUserId;
        var approver = CreateController(db, organizationContext, approverUserId, PermissionCodes.HRLeaveApprove);
        var approved = await approver.ApproveRequest(
            request.Id,
            new ResolveEmployeeLeaveRequest(null),
            CancellationToken.None);
        Assert.IsType<OkObjectResult>(approved.Result);
        var employeeNotice = await db.NotificationMessages.SingleAsync(
            message => message.Recipient == "employee@example.test");
        Assert.DoesNotContain("Confidential reason", employeeNotice.Body);
        Assert.DoesNotContain("Confidential", employeeNotice.Subject);
    }

    private static async Task<IReadOnlyList<EmployeeLeaveBalanceResponse>> LoadBalance(
        EmployeeLeaveController controller,
        Guid employeeId)
    {
        var result = await controller.Balances(employeeId, DateTime.UtcNow.Year, CancellationToken.None);
        return Assert.IsAssignableFrom<IReadOnlyList<EmployeeLeaveBalanceResponse>>(
            Assert.IsType<OkObjectResult>(result.Result).Value);
    }

    private static LeaveType NewUntrackedLeaveType(Guid organizationId) => new()
    {
        OrganizationId = organizationId,
        Code = "UNPAID",
        Name = "Unpaid leave",
        IsPaid = false,
        TracksBalance = false,
        IsActive = true
    };

    private static CredoraDbContext CreateDb(TestOrganizationContext organizationContext)
    {
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new CredoraDbContext(
            options,
            organizationContext,
            organizationContext,
            new EphemeralDataProtectionProvider());
    }

    private static Organization NewOrganization(Guid id) => new()
    {
        Id = id,
        Code = $"ORG-{id:N}"[..12],
        Name = "Leave Test Organization"
    };

    private static DateOnly FirstMondayOfJanuary(int year)
    {
        var date = new DateOnly(year, 1, 1);
        while (date.DayOfWeek != DayOfWeek.Monday) date = date.AddDays(1);
        return date;
    }

    private static EmployeeLeaveController CreateController(
        CredoraDbContext db,
        TestOrganizationContext organizationContext,
        Guid userId,
        string permission)
    {
        var controller = new EmployeeLeaveController(db, organizationContext, organizationContext)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(
                    [
                        new Claim("organization_id", organizationContext.OrganizationId!.Value.ToString()),
                        new Claim("permission", permission)
                    ], "test"))
                }
            }
        };
        organizationContext.UserId = userId;
        return controller;
    }

    private sealed class TestOrganizationContext(Guid organizationId, Guid userId) :
        IOrganizationContext,
        ICurrentActorContext
    {
        public Guid? OrganizationId => organizationId;
        public bool HasOrganization => true;
        public Guid? UserId { get; set; } = userId;
    }
}
