using Credora.Domain.HR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrganizationEntity = Credora.Domain.Organizations.Organization;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class SalaryStructureConfiguration : IEntityTypeConfiguration<SalaryStructure>
{
    public void Configure(EntityTypeBuilder<SalaryStructure> builder)
    {
        builder.ToTable("salary_structures");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.BasicPay).HasPrecision(18, 4);
        builder.Property(x => x.Allowances).HasPrecision(18, 4);
        builder.Property(x => x.Deductions).HasPrecision(18, 4);
        builder.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.HasIndex(x => new { x.OrganizationId, x.EmployeeId, x.EffectiveFrom });
        builder.HasOne(x => x.Employee)
            .WithMany()
            .HasForeignKey(x => new { x.EmployeeId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<OrganizationEntity>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(x =>
        {
            x.HasCheckConstraint("CK_salary_basic_pay", "\"BasicPay\" >= 0");
            x.HasCheckConstraint("CK_salary_allowances", "\"Allowances\" >= 0");
            x.HasCheckConstraint("CK_salary_deductions", "\"Deductions\" >= 0");
        });
    }
}
