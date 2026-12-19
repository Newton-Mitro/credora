using Credora.Domain.Loans;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class LoanApplicationRepaymentEntryConfiguration : IEntityTypeConfiguration<LoanApplicationRepaymentEntry>
{
    public void Configure(EntityTypeBuilder<LoanApplicationRepaymentEntry> builder)
    {
        builder.ToTable("loan_application_repayment_entries");
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.Id, x.OrganizationId });
        builder.Property(x => x.Amount).HasPrecision(18, 4).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.ReversalJournalPostingId);
        builder.HasIndex(x => new { x.OrganizationId, x.LoanApplicationId, x.IdempotencyKey }).IsUnique();
        builder.HasIndex(x => new { x.InstallmentId, x.OrganizationId, x.PaymentDate });
        builder.HasOne<LoanApplication>().WithMany()
            .HasForeignKey(x => new { x.LoanApplicationId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
