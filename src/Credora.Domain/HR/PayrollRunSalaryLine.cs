using Credora.Domain.Common;

namespace Credora.Domain.HR;

public sealed class PayrollRunSalaryLine : OrganizationScopedEntity
{
    public Guid PayrollRunId { get; set; }
    public Guid SalaryStructureId { get; set; }
    public Guid EmployeeId { get; set; }
    public string EmployeeNumber { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public DateOnly SalaryEffectiveFrom { get; set; }
    public decimal BasicPay { get; set; }
    public decimal Allowances { get; set; }
    public decimal Deductions { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public PayrollRun? PayrollRun { get; set; }
}
