using Credora.Domain.Loans;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class LoanApplicationRepaymentScheduleConfiguration : IEntityTypeConfiguration<LoanApplicationRepaymentSchedule>
{
    public void Configure(EntityTypeBuilder<LoanApplicationRepaymentSchedule> builder)
    {
        builder.ToTable("loan_application_repayment_schedules");
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.Id, x.OrganizationId });
        builder.Property(x => x.TotalPrincipal).HasPrecision(18, 4).IsRequired();
        builder.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(1000).IsRequired();
        builder.HasOne<LoanApplication>().WithOne(x => x.RepaymentSchedule)
            .HasForeignKey<LoanApplicationRepaymentSchedule>(x => new { x.LoanApplicationId, x.OrganizationId })
            .HasPrincipalKey<LoanApplication>(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(x => x.Installments).WithOne()
            .HasForeignKey(x => new { x.RepaymentScheduleId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
