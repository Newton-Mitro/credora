using Credora.Domain.HR;

namespace Credora.Api.Contracts;

public sealed record CreateEmployeeRequest(
    string EmployeeNumber,
    string DisplayName,
    Guid? UserId,
    string? Email,
    string? Phone,
    DateOnly? JoinedOn,
    Guid? BranchId = null);

public sealed record CreateAttendanceRequest(
    Guid EmployeeId,
    DateOnly WorkDate,
    AttendanceStatus Status,
    string? Notes);

public sealed record CreateSalaryStructureRequest(
    Guid EmployeeId,
    string BasicPay,
    string HousingAllowance,
    string TransportAllowance,
    string MedicalAllowance,
    string OtherAllowances,
    string PensionDeduction,
    string TaxDeduction,
    string LoanDeduction,
    string OtherDeductions,
    DateOnly EffectiveFrom);

public sealed record CreatePayrollRunRequest(
    DateOnly PeriodStart,
    DateOnly PeriodEnd,
    Guid IdempotencyKey,
    string? Notes,
    Guid? BranchId = null);

public sealed record PayrollRunSalaryLineResponse(
    Guid Id,
    Guid EmployeeId,
    string EmployeeNumber,
    string EmployeeName,
    DateOnly SalaryEffectiveFrom,
    decimal BasicPay,
    decimal HousingAllowance,
    decimal TransportAllowance,
    decimal MedicalAllowance,
    decimal OtherAllowances,
    decimal Allowances,
    decimal PensionDeduction,
    decimal TaxDeduction,
    decimal LoanDeduction,
    decimal OtherDeductions,
    decimal Deductions,
    decimal GrossPay,
    decimal NetPay,
    string CurrencyCode);

public sealed record PayrollRunCalculationBasisResponse(
    Guid PayrollRunId,
    bool SnapshotAvailable,
    string? Description,
    IReadOnlyList<PayrollRunSalaryLineResponse> Lines);

public sealed record ResolvePayrollRunRequest(string Notes);
