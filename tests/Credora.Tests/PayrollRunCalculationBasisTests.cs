using Credora.Api.Contracts;
using Credora.Api.Controllers;
using Credora.Application.Abstractions;
using Credora.Domain.HR;
using Credora.Domain.Organizations;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Credora.Tests;

public sealed class PayrollRunCalculationBasisTests
{
    [Fact]
    public async Task PayrollRunRejectsMixedSalaryCurrencies()
    {
        var organizationId = Guid.NewGuid();
        var actor = new TestOrganizationActor(organizationId, null);
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = new CredoraDbContext(
            options,
            actor,
            actor,
            new EphemeralDataProtectionProvider());
        var employees = new[]
        {
            new Employee { OrganizationId = organizationId, EmployeeNumber = "E-001", DisplayName = "Employee One" },
            new Employee { OrganizationId = organizationId, EmployeeNumber = "E-002", DisplayName = "Employee Two" }
        };
        db.Employees.AddRange(employees);
        db.SalaryStructures.AddRange(
            new SalaryStructure
            {
                OrganizationId = organizationId,
                EmployeeId = employees[0].Id,
                BasicPay = 100,
                CurrencyCode = "USD",
                EffectiveFrom = new DateOnly(2026, 1, 1)
            },
            new SalaryStructure
            {
                OrganizationId = organizationId,
                EmployeeId = employees[1].Id,
                BasicPay = 100,
                CurrencyCode = "EUR",
                EffectiveFrom = new DateOnly(2026, 1, 1)
            });
        await db.SaveChangesAsync();

        var result = await new HRController(db, actor, actor).CreatePayrollRun(
            new CreatePayrollRunRequest(
                new DateOnly(2026, 2, 1),
                new DateOnly(2026, 2, 28),
                Guid.NewGuid(),
                null),
            CancellationToken.None);

        Assert.IsType<ConflictObjectResult>(result.Result);
        Assert.Empty(await db.PayrollRuns.ToListAsync());
    }

    [Fact]
    public async Task PayrollRunUsesBranchScopedLatestSalaryAndKeepsItsInputSnapshot()
    {
        var organizationId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var otherBranchId = Guid.NewGuid();
        var actor = new TestOrganizationActor(organizationId, branchId);
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = new CredoraDbContext(
            options,
            actor,
            actor,
            new EphemeralDataProtectionProvider());

        db.Branches.AddRange(
            new Branch { Id = branchId, OrganizationId = organizationId, Code = "MAIN", Name = "Main" },
            new Branch { Id = otherBranchId, OrganizationId = organizationId, Code = "OTHER", Name = "Other" });
        var employee = new Employee
        {
            OrganizationId = organizationId,
            BranchId = branchId,
            EmployeeNumber = "E-001",
            DisplayName = "Employee One"
        };
        var otherEmployee = new Employee
        {
            OrganizationId = organizationId,
            BranchId = otherBranchId,
            EmployeeNumber = "E-002",
            DisplayName = "Employee Two"
        };
        db.Employees.AddRange(employee, otherEmployee);
        var effectiveStructure = new SalaryStructure
        {
            OrganizationId = organizationId,
            EmployeeId = employee.Id,
            BasicPay = 125,
            Allowances = 20,
            Deductions = 10,
            CurrencyCode = "USD",
            EffectiveFrom = new DateOnly(2026, 2, 1)
        };
        db.SalaryStructures.AddRange(
            new SalaryStructure
            {
                OrganizationId = organizationId,
                EmployeeId = employee.Id,
                BasicPay = 100,
                Allowances = 10,
                Deductions = 5,
                CurrencyCode = "USD",
                EffectiveFrom = new DateOnly(2026, 1, 1)
            },
            effectiveStructure,
            new SalaryStructure
            {
                OrganizationId = organizationId,
                EmployeeId = employee.Id,
                BasicPay = 500,
                Allowances = 0,
                Deductions = 0,
                CurrencyCode = "USD",
                EffectiveFrom = new DateOnly(2026, 3, 1)
            },
            new SalaryStructure
            {
                OrganizationId = organizationId,
                EmployeeId = otherEmployee.Id,
                BasicPay = 900,
                Allowances = 0,
                Deductions = 0,
                CurrencyCode = "USD",
                EffectiveFrom = new DateOnly(2026, 2, 1)
            });
        await db.SaveChangesAsync();

        var controller = new HRController(db, actor, actor);
        var createResult = await controller.CreatePayrollRun(
            new CreatePayrollRunRequest(
                new DateOnly(2026, 2, 1),
                new DateOnly(2026, 2, 28),
                Guid.NewGuid(),
                null,
                branchId),
            CancellationToken.None);

        var run = Assert.IsType<PayrollRun>(Assert.IsType<OkObjectResult>(createResult.Result).Value);
        Assert.Equal(145m, run.GrossPay);
        Assert.Equal(10m, run.Deductions);
        Assert.Equal(135m, run.NetPay);
        Assert.Equal("USD", run.CurrencyCode);
        Assert.Equal("latest-effective-salary-structure-v1", run.CalculationBasisVersion);

        var line = await db.PayrollRunSalaryLines.SingleAsync();
        Assert.Equal(employee.Id, line.EmployeeId);
        Assert.Equal(effectiveStructure.Id, line.SalaryStructureId);
        Assert.Equal(125m, line.BasicPay);

        effectiveStructure.BasicPay = 999;
        await db.SaveChangesAsync();
        var basisResult = await controller.PayrollRunCalculationBasis(run.Id, CancellationToken.None);
        var basis = Assert.IsType<PayrollRunCalculationBasisResponse>(
            Assert.IsType<OkObjectResult>(basisResult.Result).Value);

        Assert.True(basis.SnapshotAvailable);
        Assert.Single(basis.Lines);
        Assert.Equal(125m, basis.Lines[0].BasicPay);
        Assert.Equal(145m, basis.Lines[0].GrossPay);
    }

    private sealed class TestOrganizationActor(Guid organizationId, Guid? assignedBranchId) :
        IOrganizationContext,
        ICurrentActorContext
    {
        public Guid? OrganizationId => organizationId;
        public bool HasOrganization => true;
        public Guid? UserId { get; } = Guid.NewGuid();
        public Guid? AssignedBranchId => assignedBranchId;
    }
}
