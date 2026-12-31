using Credora.Domain.HR;
using Credora.Domain.Organizations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrganizationEntity = Credora.Domain.Organizations.Organization;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class PayrollRunSalaryLineConfiguration : IEntityTypeConfiguration<PayrollRunSalaryLine>
{
    public void Configure(EntityTypeBuilder<PayrollRunSalaryLine> builder)
    {
        builder.ToTable("payroll_run_salary_lines", table =>
        {
            table.HasCheckConstraint("CK_payroll_line_basic_pay", "\"BasicPay\" >= 0");
            table.HasCheckConstraint("CK_payroll_line_housing_allowance", "\"HousingAllowance\" >= 0");
            table.HasCheckConstraint("CK_payroll_line_transport_allowance", "\"TransportAllowance\" >= 0");
            table.HasCheckConstraint("CK_payroll_line_medical_allowance", "\"MedicalAllowance\" >= 0");
            table.HasCheckConstraint("CK_payroll_line_other_allowances", "\"OtherAllowances\" >= 0");
            table.HasCheckConstraint("CK_payroll_line_pension_deduction", "\"PensionDeduction\" >= 0");
            table.HasCheckConstraint("CK_payroll_line_tax_deduction", "\"TaxDeduction\" >= 0");
            table.HasCheckConstraint("CK_payroll_line_loan_deduction", "\"LoanDeduction\" >= 0");
            table.HasCheckConstraint("CK_payroll_line_other_deductions", "\"OtherDeductions\" >= 0");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.EmployeeNumber).HasMaxLength(30).IsRequired();
        builder.Property(x => x.EmployeeName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.BasicPay).HasPrecision(18, 4);
        builder.Property(x => x.HousingAllowance).HasPrecision(18, 4);
        builder.Property(x => x.TransportAllowance).HasPrecision(18, 4);
        builder.Property(x => x.MedicalAllowance).HasPrecision(18, 4);
        builder.Property(x => x.OtherAllowances).HasPrecision(18, 4);
        builder.Property(x => x.PensionDeduction).HasPrecision(18, 4);
        builder.Property(x => x.TaxDeduction).HasPrecision(18, 4);
        builder.Property(x => x.LoanDeduction).HasPrecision(18, 4);
        builder.Property(x => x.OtherDeductions).HasPrecision(18, 4);
        builder.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.HasIndex(x => new { x.OrganizationId, x.PayrollRunId, x.EmployeeId }).IsUnique();
        builder.HasOne(x => x.PayrollRun)
            .WithMany()
            .HasForeignKey(x => new { x.PayrollRunId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<OrganizationEntity>()
            .WithMany()
            .HasForeignKey(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
