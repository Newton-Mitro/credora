using Credora.Domain.Common;

namespace Credora.Domain.HR;

public sealed class SalaryStructure : OrganizationScopedEntity
{
    public Guid EmployeeId { get; set; }
    public decimal BasicPay { get; set; }
    public decimal HousingAllowance { get; set; }
    public decimal TransportAllowance { get; set; }
    public decimal MedicalAllowance { get; set; }
    public decimal OtherAllowances { get; set; }
    public decimal PensionDeduction { get; set; }
    public decimal TaxDeduction { get; set; }
    public decimal LoanDeduction { get; set; }
    public decimal OtherDeductions { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public DateOnly EffectiveFrom { get; set; }
    public Employee? Employee { get; set; }
}
