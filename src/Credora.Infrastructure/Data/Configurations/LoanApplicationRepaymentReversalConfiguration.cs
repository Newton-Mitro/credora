using Credora.Domain.Loans;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class LoanApplicationRepaymentReversalConfiguration
    : IEntityTypeConfiguration<LoanApplicationRepaymentReversal>
{
    public void Configure(EntityTypeBuilder<LoanApplicationRepaymentReversal> builder)
    {
        builder.ToTable("loan_application_repayment_reversals");
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.Id, x.OrganizationId });
        builder.Property(x => x.Amount).HasPrecision(18, 4).IsRequired();
        builder.Property(x => x.Reason).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.ApprovalNotes).HasMaxLength(1000);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.HasIndex(x => new { x.OrganizationId, x.LoanApplicationId, x.IdempotencyKey }).IsUnique();
        builder.HasIndex(x => new { x.OrganizationId, x.RepaymentEntryId, x.Status });
        builder.HasOne<LoanApplication>().WithMany(x => x.RepaymentReversals)
            .HasForeignKey(x => new { x.LoanApplicationId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<LoanApplicationRepaymentEntry>().WithMany()
            .HasForeignKey(x => new { x.RepaymentEntryId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
