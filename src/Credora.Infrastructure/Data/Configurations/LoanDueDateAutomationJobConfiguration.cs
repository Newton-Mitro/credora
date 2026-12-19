using Credora.Domain.Loans;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class LoanDueDateAutomationJobConfiguration
    : IEntityTypeConfiguration<LoanDueDateAutomationJob>
{
    public void Configure(EntityTypeBuilder<LoanDueDateAutomationJob> builder)
    {
        builder.ToTable("loan_due_date_automation_jobs");
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.Id, x.OrganizationId });
        builder.Property(x => x.Action).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.LastError).HasMaxLength(1000);
        builder.HasIndex(x => new { x.OrganizationId, x.LoanAccountId, x.RepaymentInstallmentId, x.Action })
            .IsUnique();
        builder.HasIndex(x => new { x.OrganizationId, x.Status, x.NextAttemptAt });
        builder.HasOne<LoanAccount>().WithMany()
            .HasForeignKey(x => new { x.LoanAccountId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<LoanApplicationRepaymentInstallment>().WithMany()
            .HasForeignKey(x => new { x.RepaymentInstallmentId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
