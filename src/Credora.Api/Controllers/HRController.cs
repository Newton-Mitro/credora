using System.Globalization;
using Credora.Api.Authorization;
using Credora.Api.Branches;
using Credora.Api.Contracts;
using Credora.Application.Abstractions;
using Credora.Domain.HR;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Credora.Api.Controllers;

[ApiController]
[Route("api/v1/hr")]
public sealed class HRController(
    CredoraDbContext db,
    IOrganizationContext organization,
    ICurrentActorContext actor) : ControllerBase
{
    [HttpGet("employees")]
    [Authorize(Policy = PermissionCodes.HRAccess)]
    public async Task<ActionResult<IReadOnlyList<Employee>>> Employees(CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        return Ok(await db.Employees.AsNoTracking().OrderBy(x => x.DisplayName).ToListAsync(cancellationToken));
    }

    [HttpPost("employees")]
    [Authorize(Policy = PermissionCodes.HRManage)]
    public async Task<ActionResult<Employee>> CreateEmployee(CreateEmployeeRequest request, CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!OrganizationBranchAssignment.CanSelect(request.BranchId, actor.AssignedBranchId, User))
            return Forbid();
        var branchId = OrganizationBranchAssignment.ForCreate(request.BranchId, actor.AssignedBranchId);
        if (!await OrganizationBranchValidator.IsValidAsync(db, branchId, cancellationToken))
        {
            return BadRequest("The selected branch was not found in the active organization.");
        }
        var number = request.EmployeeNumber.Trim().ToUpperInvariant();
        var name = request.DisplayName.Trim();
        if (number.Length is < 2 or > 30 || name.Length is < 2 or > 200)
            return BadRequest("Employee number and display name are required.");
        if (await db.Employees.AnyAsync(x => x.EmployeeNumber == number, cancellationToken))
            return Conflict("An employee with this number already exists in the organization.");

        var employee = new Employee
        {
            OrganizationId = organization.OrganizationId.Value,
            BranchId = branchId,
            EmployeeNumber = number,
            DisplayName = name,
            UserId = request.UserId,
            Email = Normalize(request.Email),
            Phone = Normalize(request.Phone),
            JoinedOn = request.JoinedOn
        };
        db.Employees.Add(employee);
        await db.SaveChangesAsync(cancellationToken);
        return Ok(employee);
    }

    [HttpGet("attendance")]
    [Authorize(Policy = PermissionCodes.HRAccess)]
    public async Task<ActionResult<IReadOnlyList<AttendanceRecord>>> Attendance(CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        return Ok(await db.AttendanceRecords.AsNoTracking()
            .Include(x => x.Employee)
            .OrderByDescending(x => x.WorkDate)
            .Take(500)
            .ToListAsync(cancellationToken));
    }

    [HttpPost("attendance")]
    [Authorize(Policy = PermissionCodes.HRManage)]
    public async Task<ActionResult<AttendanceRecord>> RecordAttendance(CreateAttendanceRequest request, CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!Enum.IsDefined(request.Status))
            return BadRequest("Choose a valid attendance status.");
        if (!await db.Employees.AnyAsync(x => x.Id == request.EmployeeId && x.Status != EmployeeStatus.Separated, cancellationToken))
            return Conflict("The employee is not active in this organization.");

        var existing = await db.AttendanceRecords.SingleOrDefaultAsync(
            x => x.EmployeeId == request.EmployeeId && x.WorkDate == request.WorkDate,
            cancellationToken);
        if (existing is not null)
            return Conflict("Attendance is already recorded for this employee and date.");

        var record = new AttendanceRecord
        {
            OrganizationId = organization.OrganizationId.Value,
            EmployeeId = request.EmployeeId,
            WorkDate = request.WorkDate,
            Status = request.Status,
            Notes = Normalize(request.Notes)
        };
        db.AttendanceRecords.Add(record);
        await db.SaveChangesAsync(cancellationToken);
        return Ok(record);
    }

    [HttpGet("salary-structures")]
    [Authorize(Policy = PermissionCodes.HRAccess)]
    public async Task<ActionResult<IReadOnlyList<SalaryStructure>>> SalaryStructures(CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        return Ok(await db.SalaryStructures.AsNoTracking()
            .Include(x => x.Employee)
            .OrderByDescending(x => x.EffectiveFrom)
            .ToListAsync(cancellationToken));
    }

    [HttpPost("salary-structures")]
    [Authorize(Policy = PermissionCodes.HRManage)]
    public async Task<ActionResult<SalaryStructure>> CreateSalary(CreateSalaryStructureRequest request, CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!TryMoney(request.BasicPay, out var basic) || basic < 0 ||
            !TryMoney(request.HousingAllowance, out var housingAllowance) || housingAllowance < 0 ||
            !TryMoney(request.TransportAllowance, out var transportAllowance) || transportAllowance < 0 ||
            !TryMoney(request.MedicalAllowance, out var medicalAllowance) || medicalAllowance < 0 ||
            !TryMoney(request.OtherAllowances, out var otherAllowances) || otherAllowances < 0 ||
            !TryMoney(request.PensionDeduction, out var pensionDeduction) || pensionDeduction < 0 ||
            !TryMoney(request.TaxDeduction, out var taxDeduction) || taxDeduction < 0 ||
            !TryMoney(request.LoanDeduction, out var loanDeduction) || loanDeduction < 0 ||
            !TryMoney(request.OtherDeductions, out var otherDeductions) || otherDeductions < 0)
            return BadRequest("Enter valid non-negative salary amounts with at most four decimal places.");

        var employee = await db.Employees.SingleOrDefaultAsync(x => x.Id == request.EmployeeId, cancellationToken);
        if (employee is null) return NotFound("Employee not found.");
        var currency = await db.Organizations
            .Where(x => x.Id == organization.OrganizationId.Value)
            .Select(x => x.CurrencyCode)
            .SingleAsync(cancellationToken);

        var structure = new SalaryStructure
        {
            OrganizationId = organization.OrganizationId.Value,
            EmployeeId = employee.Id,
            BasicPay = basic,
            HousingAllowance = housingAllowance,
            TransportAllowance = transportAllowance,
            MedicalAllowance = medicalAllowance,
            OtherAllowances = otherAllowances,
            PensionDeduction = pensionDeduction,
            TaxDeduction = taxDeduction,
            LoanDeduction = loanDeduction,
            OtherDeductions = otherDeductions,
            CurrencyCode = currency.ToUpperInvariant(),
            EffectiveFrom = request.EffectiveFrom
        };
        db.SalaryStructures.Add(structure);
        await db.SaveChangesAsync(cancellationToken);
        return Ok(structure);
    }

    [HttpGet("payroll-runs")]
    [Authorize(Policy = PermissionCodes.HRAccess)]
    public async Task<ActionResult<IReadOnlyList<PayrollRun>>> PayrollRuns(CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        return Ok(await db.PayrollRuns.AsNoTracking()
            .OrderByDescending(x => x.PeriodEnd)
            .ToListAsync(cancellationToken));
    }

    [HttpGet("payroll-runs/{id:guid}/calculation-basis")]
    [Authorize(Policy = PermissionCodes.HRAccess)]
    public async Task<ActionResult<PayrollRunCalculationBasisResponse>> PayrollRunCalculationBasis(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        var run = await db.PayrollRuns.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (run is null) return NotFound();

        var snapshots = await db.PayrollRunSalaryLines.AsNoTracking()
            .Where(x => x.PayrollRunId == id)
            .OrderBy(x => x.EmployeeNumber)
            .ToListAsync(cancellationToken);
        var lines = snapshots.Select(line =>
        {
            var allowances = line.HousingAllowance + line.TransportAllowance +
                line.MedicalAllowance + line.OtherAllowances;
            var deductions = line.PensionDeduction + line.TaxDeduction +
                line.LoanDeduction + line.OtherDeductions;
            var grossPay = line.BasicPay + allowances;
            return new PayrollRunSalaryLineResponse(
                line.Id,
                line.EmployeeId,
                line.EmployeeNumber,
                line.EmployeeName,
                line.SalaryEffectiveFrom,
                line.BasicPay,
                line.HousingAllowance,
                line.TransportAllowance,
                line.MedicalAllowance,
                line.OtherAllowances,
                allowances,
                line.PensionDeduction,
                line.TaxDeduction,
                line.LoanDeduction,
                line.OtherDeductions,
                deductions,
                grossPay,
                grossPay - deductions,
                line.CurrencyCode);
        }).ToList();

        var snapshotAvailable = run.CalculationBasisVersion == "itemized-salary-structure-v2";
        return Ok(new PayrollRunCalculationBasisResponse(
            run.Id,
            snapshotAvailable,
            snapshotAvailable
                ? "Uses each employee's latest salary structure effective on the period end. Listed earnings and deductions are applied in full; attendance-based proration and automatic tax calculation are not applied."
                : null,
            lines));
    }

    [HttpPost("payroll-runs")]
    [Authorize(Policy = PermissionCodes.HRPayrollManage)]
    public async Task<ActionResult<PayrollRun>> CreatePayrollRun(
        CreatePayrollRunRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (!OrganizationBranchAssignment.CanSelect(request.BranchId, actor.AssignedBranchId, User))
            return Forbid();
        var branchId = OrganizationBranchAssignment.ForCreate(request.BranchId, actor.AssignedBranchId);
        if (!await OrganizationBranchValidator.IsValidAsync(db, branchId, cancellationToken))
        {
            return BadRequest("The selected branch was not found in the active organization.");
        }
        if (request.IdempotencyKey == Guid.Empty || request.PeriodEnd < request.PeriodStart)
            return BadRequest("Provide a valid period and idempotency key.");

        var existing = await db.PayrollRuns.SingleOrDefaultAsync(x => x.IdempotencyKey == request.IdempotencyKey, cancellationToken);
        if (existing is not null) return Ok(existing);

        var salaryStructureQuery = db.SalaryStructures
            .Include(x => x.Employee)
            .Where(x => x.EffectiveFrom <= request.PeriodEnd)
            .AsQueryable();
        if (branchId.HasValue)
            salaryStructureQuery = salaryStructureQuery.Where(x => x.Employee!.BranchId == branchId);
        var activeStructures = await salaryStructureQuery
            .OrderByDescending(x => x.EffectiveFrom)
            .ThenByDescending(x => x.Id)
            .ToListAsync(cancellationToken);
        var latestByEmployee = activeStructures
            .GroupBy(x => x.EmployeeId)
            .ToDictionary(x => x.Key, x => x.First());
        var currencies = latestByEmployee.Values
            .Select(x => x.CurrencyCode)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (currencies.Length > 1)
            return Conflict("Payroll cannot combine salary structures in different currencies.");

        var currencyCode = currencies.SingleOrDefault() ??
            await db.Organizations
                .Where(x => x.Id == organization.OrganizationId.Value)
                .Select(x => x.CurrencyCode)
                .SingleAsync(cancellationToken);
        var run = new PayrollRun
        {
            OrganizationId = organization.OrganizationId.Value,
            BranchId = branchId,
            CurrencyCode = currencyCode,
            Reference = $"PAYRUN-{Guid.NewGuid():N}".ToUpperInvariant(),
            PeriodStart = request.PeriodStart,
            PeriodEnd = request.PeriodEnd,
            Status = PayrollRunStatus.Draft,
            CalculationBasisVersion = "itemized-salary-structure-v2",
            CreatedById = actor.UserId.Value,
            IdempotencyKey = request.IdempotencyKey,
            ResolutionNotes = Normalize(request.Notes)
        };
        var salaryLines = latestByEmployee.Values.Select(structure =>
        {
            var employee = structure.Employee ??
                throw new InvalidOperationException("A salary structure must have an employee.");
            return new PayrollRunSalaryLine
            {
                OrganizationId = organization.OrganizationId.Value,
                PayrollRunId = run.Id,
                SalaryStructureId = structure.Id,
                EmployeeId = employee.Id,
                EmployeeNumber = employee.EmployeeNumber,
                EmployeeName = employee.DisplayName,
                SalaryEffectiveFrom = structure.EffectiveFrom,
                BasicPay = structure.BasicPay,
                HousingAllowance = structure.HousingAllowance,
                TransportAllowance = structure.TransportAllowance,
                MedicalAllowance = structure.MedicalAllowance,
                OtherAllowances = structure.OtherAllowances,
                PensionDeduction = structure.PensionDeduction,
                TaxDeduction = structure.TaxDeduction,
                LoanDeduction = structure.LoanDeduction,
                OtherDeductions = structure.OtherDeductions,
                CurrencyCode = currencyCode
            };
        }).ToList();
        run.GrossPay = salaryLines.Sum(x =>
            x.BasicPay + x.HousingAllowance + x.TransportAllowance +
            x.MedicalAllowance + x.OtherAllowances);
        run.Deductions = salaryLines.Sum(x =>
            x.PensionDeduction + x.TaxDeduction + x.LoanDeduction + x.OtherDeductions);
        run.NetPay = run.GrossPay - run.Deductions;
        db.PayrollRuns.Add(run);
        db.PayrollRunSalaryLines.AddRange(salaryLines);
        await db.SaveChangesAsync(cancellationToken);
        return Ok(run);
    }

    [HttpPost("payroll-runs/{id:guid}/submit")]
    [Authorize(Policy = PermissionCodes.HRPayrollManage)]
    public async Task<ActionResult<PayrollRun>> SubmitPayroll(Guid id, CancellationToken cancellationToken)
    {
        if (!actor.UserId.HasValue) return Unauthorized();
        var run = await db.PayrollRuns.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (run is null) return NotFound();
        if (run.Status != PayrollRunStatus.Draft) return Conflict("Only a draft payroll run can be submitted.");
        run.Status = PayrollRunStatus.Submitted;
        run.SubmittedById = actor.UserId.Value;
        run.SubmittedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return Ok(run);
    }

    [HttpPost("payroll-runs/{id:guid}/approve")]
    [Authorize(Policy = PermissionCodes.HRPayrollApprove)]
    public async Task<ActionResult<PayrollRun>> ApprovePayroll(Guid id, ResolvePayrollRunRequest request, CancellationToken cancellationToken)
    {
        if (!actor.UserId.HasValue) return Unauthorized();
        var run = await db.PayrollRuns.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (run is null) return NotFound();
        if (run.Status != PayrollRunStatus.Submitted) return Conflict("Only a submitted payroll run can be approved.");
        if (run.SubmittedById == actor.UserId.Value) return Conflict("The submitter cannot approve the payroll run.");
        run.Status = PayrollRunStatus.Approved;
        run.ResolvedById = actor.UserId.Value;
        run.ResolvedAt = DateTimeOffset.UtcNow;
        run.ResolutionNotes = Normalize(request.Notes);
        await db.SaveChangesAsync(cancellationToken);
        return Ok(run);
    }

    [HttpPost("payroll-runs/{id:guid}/reject")]
    [Authorize(Policy = PermissionCodes.HRPayrollApprove)]
    public async Task<ActionResult<PayrollRun>> RejectPayroll(Guid id, ResolvePayrollRunRequest request, CancellationToken cancellationToken)
    {
        if (!actor.UserId.HasValue) return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.Notes))
            return BadRequest("A rejection reason is required.");
        var run = await db.PayrollRuns.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (run is null) return NotFound();
        if (run.Status != PayrollRunStatus.Submitted) return Conflict("Only a submitted payroll run can be rejected.");
        if (run.SubmittedById == actor.UserId.Value) return Conflict("The submitter cannot reject the payroll run.");
        run.Status = PayrollRunStatus.Rejected;
        run.ResolvedById = actor.UserId.Value;
        run.ResolvedAt = DateTimeOffset.UtcNow;
        run.ResolutionNotes = request.Notes.Trim();
        await db.SaveChangesAsync(cancellationToken);
        return Ok(run);
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool TryMoney(string value, out decimal amount) =>
        decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out amount) &&
        decimal.Round(amount, 4) == amount &&
        amount <= 99999999999999.9999m;
}
