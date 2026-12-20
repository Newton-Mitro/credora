using System.Security.Claims;
using Credora.Api.Authorization;
using Credora.Api.Controllers;
using Credora.Api.Contracts;
using Credora.Api.HR;
using Credora.Application.Abstractions;
using Credora.Domain.HR;
using Credora.Domain.Organizations;
using Credora.Infrastructure.Data;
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
