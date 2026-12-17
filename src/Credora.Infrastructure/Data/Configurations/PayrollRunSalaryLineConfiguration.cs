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
            table.HasCheckConstraint("CK_payroll_line_allowances", "\"Allowances\" >= 0");
            table.HasCheckConstraint("CK_payroll_line_deductions", "\"Deductions\" >= 0");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.EmployeeNumber).HasMaxLength(30).IsRequired();
        builder.Property(x => x.EmployeeName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.BasicPay).HasPrecision(18, 4);
        builder.Property(x => x.Allowances).HasPrecision(18, 4);
        builder.Property(x => x.Deductions).HasPrecision(18, 4);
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
