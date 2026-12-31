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
    public async Task CreateSalaryPersistsEachEarningAndDeductionComponent()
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
        var employee = new Employee
        {
            OrganizationId = organizationId,
            EmployeeNumber = "E-003",
            DisplayName = "Employee Three"
        };
        db.AddRange(
            new Organization
            {
                Id = organizationId,
                Code = $"ORG-{organizationId:N}"[..12],
                Name = "Salary Test Organization",
                CurrencyCode = "USD"
            },
            employee);
        await db.SaveChangesAsync();

        var result = await new HRController(db, actor, actor).CreateSalary(
            new CreateSalaryStructureRequest(
                employee.Id,
                "125.0000",
                "12",
                "5",
                "2",
                "1",
                "4",
                "3",
                "2",
                "1",
                new DateOnly(2026, 2, 1)),
            CancellationToken.None);

        var structure = Assert.IsType<SalaryStructure>(
            Assert.IsType<OkObjectResult>(result.Result).Value);
        Assert.Equal(125m, structure.BasicPay);
        Assert.Equal(12m, structure.HousingAllowance);
        Assert.Equal(5m, structure.TransportAllowance);
        Assert.Equal(2m, structure.MedicalAllowance);
        Assert.Equal(1m, structure.OtherAllowances);
        Assert.Equal(4m, structure.PensionDeduction);
        Assert.Equal(3m, structure.TaxDeduction);
        Assert.Equal(2m, structure.LoanDeduction);
        Assert.Equal(1m, structure.OtherDeductions);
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
            HousingAllowance = 12,
            TransportAllowance = 5,
            MedicalAllowance = 2,
            OtherAllowances = 1,
            PensionDeduction = 4,
            TaxDeduction = 3,
            LoanDeduction = 2,
            OtherDeductions = 1,
            CurrencyCode = "USD",
            EffectiveFrom = new DateOnly(2026, 2, 1)
        };
        db.SalaryStructures.AddRange(
            new SalaryStructure
            {
                OrganizationId = organizationId,
                EmployeeId = employee.Id,
                BasicPay = 100,
                HousingAllowance = 5,
                TransportAllowance = 2,
                MedicalAllowance = 1,
                OtherAllowances = 2,
                PensionDeduction = 2,
                TaxDeduction = 1,
                LoanDeduction = 1,
                OtherDeductions = 1,
                CurrencyCode = "USD",
                EffectiveFrom = new DateOnly(2026, 1, 1)
            },
            effectiveStructure,
            new SalaryStructure
            {
                OrganizationId = organizationId,
                EmployeeId = employee.Id,
                BasicPay = 500,
                CurrencyCode = "USD",
                EffectiveFrom = new DateOnly(2026, 3, 1)
            },
            new SalaryStructure
            {
                OrganizationId = organizationId,
                EmployeeId = otherEmployee.Id,
                BasicPay = 900,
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
        Assert.Equal("itemized-salary-structure-v2", run.CalculationBasisVersion);

        var line = await db.PayrollRunSalaryLines.SingleAsync();
        Assert.Equal(employee.Id, line.EmployeeId);
        Assert.Equal(effectiveStructure.Id, line.SalaryStructureId);
        Assert.Equal(125m, line.BasicPay);
        Assert.Equal(12m, line.HousingAllowance);
        Assert.Equal(5m, line.TransportAllowance);
        Assert.Equal(2m, line.MedicalAllowance);
        Assert.Equal(1m, line.OtherAllowances);
        Assert.Equal(4m, line.PensionDeduction);
        Assert.Equal(3m, line.TaxDeduction);
        Assert.Equal(2m, line.LoanDeduction);
        Assert.Equal(1m, line.OtherDeductions);

        effectiveStructure.BasicPay = 999;
        await db.SaveChangesAsync();
        var basisResult = await controller.PayrollRunCalculationBasis(run.Id, CancellationToken.None);
        var basis = Assert.IsType<PayrollRunCalculationBasisResponse>(
            Assert.IsType<OkObjectResult>(basisResult.Result).Value);

        Assert.True(basis.SnapshotAvailable);
        Assert.Single(basis.Lines);
        Assert.Equal(125m, basis.Lines[0].BasicPay);
        Assert.Equal(12m, basis.Lines[0].HousingAllowance);
        Assert.Equal(5m, basis.Lines[0].TransportAllowance);
        Assert.Equal(2m, basis.Lines[0].MedicalAllowance);
        Assert.Equal(1m, basis.Lines[0].OtherAllowances);
        Assert.Equal(4m, basis.Lines[0].PensionDeduction);
        Assert.Equal(3m, basis.Lines[0].TaxDeduction);
        Assert.Equal(2m, basis.Lines[0].LoanDeduction);
        Assert.Equal(1m, basis.Lines[0].OtherDeductions);
        Assert.Equal(20m, basis.Lines[0].Allowances);
        Assert.Equal(10m, basis.Lines[0].Deductions);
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
