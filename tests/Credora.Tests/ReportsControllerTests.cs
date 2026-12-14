using Credora.Api.Contracts;
using Credora.Api.Authorization;
using Credora.Api.Branches;
using Credora.Api.Controllers;
using Credora.Application.Abstractions;
using Credora.Domain.Organizations;
using Credora.Domain.Deposits;
using Credora.Domain.Customers;
using Credora.Domain.HR;
using Credora.Domain.Memberships;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Credora.Tests;

public sealed class ReportsControllerTests
{
    [Fact]
    public async Task DashboardCountsOnlyBranchesFromTheActiveOrganization()
    {
        var organizationId = Guid.NewGuid();
        var otherOrganizationId = Guid.NewGuid();
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using (var db = CreateDbContext(options, new TestOrganizationContext(organizationId)))
        {
            db.Organizations.AddRange(
                new Organization
                {
                    Id = organizationId,
                    Code = $"ORG-{organizationId:N}",
                    Name = "Active organization"
                },
                new Organization
                {
                    Id = otherOrganizationId,
                    Code = $"ORG-{otherOrganizationId:N}",
                    Name = "Other organization"
                });
            db.Branches.Add(new Branch
            {
                OrganizationId = organizationId,
                Code = "ACTIVE",
                Name = "Active branch"
            });
            await db.SaveChangesAsync();
        }

        await using (var otherDb = CreateDbContext(options, new TestOrganizationContext(otherOrganizationId)))
        {
            otherDb.Branches.Add(new Branch
            {
                OrganizationId = otherOrganizationId,
                Code = "OTHER",
                Name = "Other branch"
            });
            await otherDb.SaveChangesAsync();
        }

        await using var queryDb = CreateDbContext(options, new TestOrganizationContext(organizationId));
        var result = await CreateReportsController(
                queryDb,
                new TestOrganizationContext(organizationId))
            .Dashboard(CancellationToken.None);

        var report = Assert.IsType<DashboardReportResponse>(
            Assert.IsType<OkObjectResult>(result.Result).Value);
        Assert.Equal(1, report.BranchCount);
        Assert.True(report.LedgerBalanced);
        Assert.Equal("0.0", report.PostedLedgerDebits);
        Assert.Equal("0.0", report.PostedLedgerCredits);
    }

    [Fact]
    public async Task DashboardRejectsRequestsWithoutAnActiveOrganization()
    {
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var organizationContext = new TestOrganizationContext(null);
        await using var db = CreateDbContext(options, organizationContext);

        var result = await new ReportsController(db, organizationContext)
            .Dashboard(CancellationToken.None);

        Assert.Equal(
            "X-Organization-Id is required.",
            Assert.IsType<BadRequestObjectResult>(result.Result).Value);
    }

    [Fact]
    public async Task DashboardFiltersBranchTotals()
    {
        var organizationId = Guid.NewGuid();
        var context = new TestOrganizationContext(organizationId);
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = CreateDbContext(options, context);

        var mainBranch = new Branch
        {
            OrganizationId = organizationId,
            Code = "MAIN",
            Name = "Main branch"
        };
        var otherBranch = new Branch
        {
            OrganizationId = organizationId,
            Code = "OTHER",
            Name = "Other branch"
        };
        db.Branches.AddRange(mainBranch, otherBranch);

        var mainCustomer = new Customer
        {
            OrganizationId = organizationId,
            BranchId = mainBranch.Id,
            CustomerType = CustomerType.Individual,
            FirstName = "Main",
            LastName = "Customer"
        };
        var otherCustomer = new Customer
        {
            OrganizationId = organizationId,
            BranchId = otherBranch.Id,
            CustomerType = CustomerType.Individual,
            FirstName = "Other",
            LastName = "Customer"
        };
        db.Customers.AddRange(mainCustomer, otherCustomer);
        db.Members.AddRange(
            new Member
            {
                OrganizationId = organizationId,
                CustomerId = mainCustomer.Id,
                MemberNumber = "MEM-MAIN",
                Status = MemberStatus.Active
            },
            new Member
            {
                OrganizationId = organizationId,
                CustomerId = otherCustomer.Id,
                MemberNumber = "MEM-OTHER",
                Status = MemberStatus.Active
            });
        db.Employees.AddRange(
            new Employee
            {
                OrganizationId = organizationId,
                BranchId = mainBranch.Id,
                EmployeeNumber = "EMP-MAIN",
                DisplayName = "Main employee",
                Status = EmployeeStatus.Active
            },
            new Employee
            {
                OrganizationId = organizationId,
                BranchId = otherBranch.Id,
                EmployeeNumber = "EMP-OTHER",
                DisplayName = "Other employee",
                Status = EmployeeStatus.Active
            });
        db.PayrollRuns.AddRange(
            new PayrollRun
            {
                OrganizationId = organizationId,
                BranchId = mainBranch.Id,
                Reference = "PAY-MAIN",
                PeriodStart = new DateOnly(2026, 12, 1),
                PeriodEnd = new DateOnly(2026, 12, 31),
                Status = PayrollRunStatus.Draft,
                IdempotencyKey = Guid.NewGuid()
            },
            new PayrollRun
            {
                OrganizationId = organizationId,
                BranchId = otherBranch.Id,
                Reference = "PAY-OTHER",
                PeriodStart = new DateOnly(2026, 12, 1),
                PeriodEnd = new DateOnly(2026, 12, 31),
                Status = PayrollRunStatus.Draft,
                IdempotencyKey = Guid.NewGuid()
            });
        await db.SaveChangesAsync();

        var result = await CreateReportsController(db, context)
            .Dashboard(CancellationToken.None, mainBranch.Id);

        var report = Assert.IsType<DashboardReportResponse>(
            Assert.IsType<OkObjectResult>(result.Result).Value);
        Assert.Equal(1, report.BranchCount);
        Assert.Equal(1, report.CustomerCount);
        Assert.Equal(1, report.ActiveMemberCount);
        Assert.Equal(1, report.EmployeeCount);
        Assert.Equal(1, report.PendingPayrollRunCount);
    }

    [Fact]
    public async Task BranchReportCountsBranchLinkedActivity()
    {
        var organizationId = Guid.NewGuid();
        var context = new TestOrganizationContext(organizationId);
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = CreateDbContext(options, context);

        var branch = new Branch
        {
            OrganizationId = organizationId,
            Code = "MAIN",
            Name = "Main branch"
        };
        var otherBranch = new Branch
        {
            OrganizationId = organizationId,
            Code = "OTHER",
            Name = "Other branch"
        };
        db.Branches.AddRange(branch, otherBranch);

        var openDay = new BranchBusinessDay
        {
            OrganizationId = organizationId,
            BranchId = branch.Id,
            BusinessDate = new DateOnly(2026, 12, 14),
            OpenedAt = DateTimeOffset.UtcNow,
            IsClosed = false
        };
        var closedDay = new BranchBusinessDay
        {
            OrganizationId = organizationId,
            BranchId = branch.Id,
            BusinessDate = new DateOnly(2026, 12, 13),
            OpenedAt = DateTimeOffset.UtcNow.AddDays(-1),
            ClosedAt = DateTimeOffset.UtcNow,
            IsClosed = true
        };
        var otherDay = new BranchBusinessDay
        {
            OrganizationId = organizationId,
            BranchId = otherBranch.Id,
            BusinessDate = new DateOnly(2026, 12, 14),
            OpenedAt = DateTimeOffset.UtcNow,
            IsClosed = false
        };
        db.BranchBusinessDays.AddRange(openDay, closedDay, otherDay);

        var openSession = new TellerSession
        {
            OrganizationId = organizationId,
            BranchBusinessDayId = openDay.Id,
            TellerUserId = Guid.NewGuid(),
            OpenedAt = DateTimeOffset.UtcNow,
            OpeningCash = 100m,
            CurrencyCode = "BDT",
            IsClosed = false
        };
        var closedSession = new TellerSession
        {
            OrganizationId = organizationId,
            BranchBusinessDayId = closedDay.Id,
            TellerUserId = Guid.NewGuid(),
            OpenedAt = DateTimeOffset.UtcNow.AddDays(-1),
            OpeningCash = 50m,
            CurrencyCode = "BDT",
            IsClosed = true
        };
        var otherSession = new TellerSession
        {
            OrganizationId = organizationId,
            BranchBusinessDayId = otherDay.Id,
            TellerUserId = Guid.NewGuid(),
            OpenedAt = DateTimeOffset.UtcNow,
            OpeningCash = 25m,
            CurrencyCode = "BDT",
            IsClosed = false
        };
        db.TellerSessions.AddRange(openSession, closedSession, otherSession);

        db.DepositCashTransactions.AddRange(
            CreateCashTransaction(organizationId, openSession.Id, DepositCashTransactionType.Deposit, 500m, DepositCashTransactionStatus.Posted),
            CreateCashTransaction(organizationId, closedSession.Id, DepositCashTransactionType.Withdrawal, 125m, DepositCashTransactionStatus.Posted),
            CreateCashTransaction(organizationId, otherSession.Id, DepositCashTransactionType.Deposit, 999m, DepositCashTransactionStatus.Posted),
            CreateCashTransaction(organizationId, openSession.Id, DepositCashTransactionType.Deposit, 75m, DepositCashTransactionStatus.PendingApproval));
        db.TellerCashTransfers.AddRange(
            new TellerCashTransfer
            {
                OrganizationId = organizationId,
                FromTellerSessionId = openSession.Id,
                ToTellerSessionId = closedSession.Id,
                Amount = 100m,
                Reason = "Cash transfer",
                Status = TellerCashTransferStatus.Accepted,
                RequestedAt = DateTimeOffset.UtcNow,
                RequestedById = Guid.NewGuid()
            },
            new TellerCashTransfer
            {
                OrganizationId = organizationId,
                FromTellerSessionId = otherSession.Id,
                ToTellerSessionId = openSession.Id,
                Amount = 999m,
                Reason = "Other branch transfer",
                Status = TellerCashTransferStatus.Accepted,
                RequestedAt = DateTimeOffset.UtcNow,
                RequestedById = Guid.NewGuid()
            });
        await db.SaveChangesAsync();

        var controller = CreateReportsController(db, context);
        var result = await controller
            .Branch(branch.Id, CancellationToken.None);

        var report = Assert.IsType<BranchReportResponse>(
            Assert.IsType<OkObjectResult>(result.Result).Value);
        Assert.Equal(2, report.BusinessDayCount);
        Assert.Equal(1, report.OpenBusinessDayCount);
        Assert.Equal(2, report.TellerSessionCount);
        Assert.Equal(1, report.OpenTellerSessionCount);
        Assert.Equal(3, report.CashTransactionCount);
        Assert.Equal(1, report.PendingCashTransactionCount);
        Assert.Equal(2, report.PostedCashTransactionCount);
        Assert.Equal("500.0", report.PostedDepositAmount);
        Assert.Equal("125.0", report.PostedWithdrawalAmount);
        Assert.Equal(2, report.CashTransferCount);
        Assert.Equal(2, report.AcceptedCashTransferCount);
        Assert.Equal("1099.0", report.AcceptedCashTransferAmount);

        var allBranchesResult = await controller.AllBranches(CancellationToken.None);
        var allBranches = Assert.IsType<BranchReportResponse>(
            Assert.IsType<OkObjectResult>(allBranchesResult.Result).Value);
        Assert.Null(allBranches.BranchId);
        Assert.Equal("All branches", allBranches.BranchName);
        Assert.Equal(3, allBranches.BusinessDayCount);
        Assert.Equal(3, allBranches.TellerSessionCount);
        Assert.Equal(2, allBranches.CashTransferCount);
        Assert.Equal("1099.0", allBranches.AcceptedCashTransferAmount);
    }

    [Fact]
    public async Task BranchScopedReportsRequireBranchReadPermission()
    {
        var organizationId = Guid.NewGuid();
        var context = new TestOrganizationContext(organizationId);
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = CreateDbContext(options, context);
        var controller = new ReportsController(db, context)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };

        var dashboard = await controller.Dashboard(CancellationToken.None, Guid.NewGuid());
        var branch = await controller.Branch(Guid.NewGuid(), CancellationToken.None);
        var allBranches = await controller.AllBranches(CancellationToken.None);
        var branches = await controller.GetBranches(CancellationToken.None);
        var export = await controller.ExportTrialBalance(
            null,
            null,
            Guid.NewGuid(),
            false,
            CancellationToken.None);

        Assert.IsType<ForbidResult>(dashboard.Result);
        Assert.IsType<ForbidResult>(branch.Result);
        Assert.IsType<ForbidResult>(allBranches.Result);
        Assert.IsType<ForbidResult>(branches.Result);
        Assert.IsType<ForbidResult>(export);
    }

    [Fact]
    public void BranchFiltersDefaultToAssignmentAndRequirePermissionForOverrides()
    {
        var assignedBranchId = Guid.NewGuid();
        var otherBranchId = Guid.NewGuid();
        var staff = new ClaimsPrincipal(new ClaimsIdentity([], "test"));
        var manager = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim("permission", PermissionCodes.BranchManage)],
            "test"));

        Assert.True(OrganizationBranchAssignment.TryResolveFilter(
            null, false, assignedBranchId, staff, out var defaultBranchId));
        Assert.Equal(assignedBranchId, defaultBranchId);
        Assert.False(OrganizationBranchAssignment.TryResolveFilter(
            otherBranchId, false, assignedBranchId, staff, out _));
        Assert.False(OrganizationBranchAssignment.TryResolveFilter(
            null, true, assignedBranchId, staff, out _));
        Assert.True(OrganizationBranchAssignment.TryResolveFilter(
            null, false, null, staff, out var unassignedBranchId));
        Assert.Null(unassignedBranchId);
        Assert.True(OrganizationBranchAssignment.TryResolveFilter(
            null, true, assignedBranchId, manager, out var allBranchesId));
        Assert.Null(allBranchesId);
    }

    private static ReportsController CreateReportsController(
        CredoraDbContext db,
        TestOrganizationContext context)
    {
        var controller = new ReportsController(db, context);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                [
                    new Claim("permission", PermissionCodes.BranchManage)
                ], "test"))
            }
        };
        return controller;
    }

    private static DepositCashTransaction CreateCashTransaction(
        Guid organizationId,
        Guid tellerSessionId,
        DepositCashTransactionType type,
        decimal amount,
        DepositCashTransactionStatus status) =>
        new()
        {
            OrganizationId = organizationId,
            DepositAccountId = Guid.NewGuid(),
            TellerSessionId = tellerSessionId,
            CashAccountId = Guid.NewGuid(),
            DepositLiabilityAccountId = Guid.NewGuid(),
            IdempotencyKey = Guid.NewGuid(),
            Amount = amount,
            Type = type,
            Status = status,
            Reference = $"TX-{Guid.NewGuid():N}",
            RecordedAt = DateTimeOffset.UtcNow,
            RecordedById = Guid.NewGuid()
        };

    private static CredoraDbContext CreateDbContext(
        DbContextOptions<CredoraDbContext> options,
        TestOrganizationContext context) =>
        new(options, context, context, new EphemeralDataProtectionProvider());

    private sealed class TestOrganizationContext(Guid? organizationId)
        : IOrganizationContext, ICurrentActorContext
    {
        public Guid? OrganizationId => organizationId;
        public bool HasOrganization => organizationId.HasValue;
        public Guid? UserId => null;
    }
}
