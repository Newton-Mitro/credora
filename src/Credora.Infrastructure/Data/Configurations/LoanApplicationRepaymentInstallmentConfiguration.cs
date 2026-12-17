using Credora.Domain.Loans;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class LoanApplicationRepaymentInstallmentConfiguration : IEntityTypeConfiguration<LoanApplicationRepaymentInstallment>
{
    public void Configure(EntityTypeBuilder<LoanApplicationRepaymentInstallment> builder)
    {
        builder.ToTable("loan_application_repayment_installments");
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.Id, x.OrganizationId });
        builder.Property(x => x.PrincipalAmount).HasPrecision(18, 4).IsRequired();
        builder.Property(x => x.InterestAmount).HasPrecision(18, 4).IsRequired();
        builder.Property(x => x.LateFeeAmount).HasPrecision(18, 4).IsRequired();
        builder.HasIndex(x => new { x.RepaymentScheduleId, x.OrganizationId, x.InstallmentNumber }).IsUnique();
        builder.HasIndex(x => new { x.OrganizationId, x.DueDate });
        builder.HasMany(x => x.RepaymentEntries).WithOne()
            .HasForeignKey(x => new { x.InstallmentId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
