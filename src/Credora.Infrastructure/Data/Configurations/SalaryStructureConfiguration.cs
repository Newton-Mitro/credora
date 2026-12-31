using Credora.Domain.HR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrganizationEntity = Credora.Domain.Organizations.Organization;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class SalaryStructureConfiguration : IEntityTypeConfiguration<SalaryStructure>
{
    public void Configure(EntityTypeBuilder<SalaryStructure> builder)
    {
        builder.ToTable("salary_structures", table =>
        {
            table.HasCheckConstraint("CK_salary_basic_pay", "\"BasicPay\" >= 0");
            table.HasCheckConstraint("CK_salary_housing_allowance", "\"HousingAllowance\" >= 0");
            table.HasCheckConstraint("CK_salary_transport_allowance", "\"TransportAllowance\" >= 0");
            table.HasCheckConstraint("CK_salary_medical_allowance", "\"MedicalAllowance\" >= 0");
            table.HasCheckConstraint("CK_salary_other_allowances", "\"OtherAllowances\" >= 0");
            table.HasCheckConstraint("CK_salary_pension_deduction", "\"PensionDeduction\" >= 0");
            table.HasCheckConstraint("CK_salary_tax_deduction", "\"TaxDeduction\" >= 0");
            table.HasCheckConstraint("CK_salary_loan_deduction", "\"LoanDeduction\" >= 0");
            table.HasCheckConstraint("CK_salary_other_deductions", "\"OtherDeductions\" >= 0");
        });
        builder.HasKey(x => x.Id);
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
        builder.HasIndex(x => new { x.OrganizationId, x.EmployeeId, x.EffectiveFrom });
        builder.HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => new { x.EmployeeId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<OrganizationEntity>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
    }
}
