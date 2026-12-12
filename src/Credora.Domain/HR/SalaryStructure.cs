using Credora.Domain.Common;

namespace Credora.Domain.HR;

public sealed class SalaryStructure : OrganizationScopedEntity
{
    public Guid EmployeeId { get; set; }
    public decimal BasicPay { get; set; }
    public decimal Allowances { get; set; }
    public decimal Deductions { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public DateOnly EffectiveFrom { get; set; }
    public Employee? Employee { get; set; }
}
