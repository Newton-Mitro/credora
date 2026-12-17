using Credora.Domain.Accounting;
using Credora.Domain.Loans;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class LoanAccountSubledgerEntryConfiguration :
    IEntityTypeConfiguration<LoanAccountSubledgerEntry>
{
    public void Configure(EntityTypeBuilder<LoanAccountSubledgerEntry> builder)
    {
        builder.ToTable("loan_account_subledger_entries");
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.Id, x.OrganizationId });
        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Amount).HasPrecision(18, 4).IsRequired();
        builder.Property(x => x.PrincipalDelta).HasPrecision(18, 4).IsRequired();
        builder.Property(x => x.InterestDelta).HasPrecision(18, 4).IsRequired();
        builder.Property(x => x.ChargesDelta).HasPrecision(18, 4).IsRequired();
        builder.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(1000).IsRequired();
        builder.HasIndex(x => new { x.OrganizationId, x.IdempotencyKey }).IsUnique();
        builder.HasIndex(x => new { x.OrganizationId, x.JournalPostingId }).IsUnique();
        builder.HasIndex(x => new { x.OrganizationId, x.LoanApplicationDisbursementRequestId })
            .IsUnique()
            .HasFilter("\"LoanApplicationDisbursementRequestId\" IS NOT NULL");
        builder.HasIndex(x => new { x.OrganizationId, x.RepaymentInstallmentId })
            .IsUnique()
            .HasFilter("\"RepaymentInstallmentId\" IS NOT NULL");
        builder.HasIndex(x => new { x.OrganizationId, x.RepaymentEntryId })
            .IsUnique()
            .HasFilter("\"RepaymentEntryId\" IS NOT NULL");
        builder.HasOne<JournalPosting>().WithMany()
            .HasForeignKey(x => new { x.JournalPostingId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<LoanApplicationDisbursementRequest>().WithMany()
            .HasForeignKey(x => new { x.LoanApplicationDisbursementRequestId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<LoanApplicationRepaymentInstallment>().WithMany()
            .HasForeignKey(x => new { x.RepaymentInstallmentId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<LoanApplicationRepaymentEntry>().WithMany()
            .HasForeignKey(x => new { x.RepaymentEntryId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
