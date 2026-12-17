using Credora.Domain.Loans;
using Credora.Domain.Accounting;
using Credora.Domain.Organizations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class LoanApplicationDisbursementRecordConfiguration : IEntityTypeConfiguration<LoanApplicationDisbursementRecord>
{
    public void Configure(EntityTypeBuilder<LoanApplicationDisbursementRecord> builder)
    {
        builder.ToTable("loan_application_disbursement_records");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Amount).HasPrecision(18, 4).IsRequired();
        builder.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Property(x => x.Channel).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.BankTransferReference).HasMaxLength(200);
        builder.Property(x => x.Notes).HasMaxLength(1000).IsRequired();
        builder.HasIndex(x => new { x.OrganizationId, x.DisbursementRequestId })
            .IsUnique()
            .HasFilter("\"DisbursementRequestId\" IS NOT NULL");
        builder.HasOne<LoanApplication>().WithOne(x => x.DisbursementRecord)
            .HasForeignKey<LoanApplicationDisbursementRecord>(x => new { x.LoanApplicationId, x.OrganizationId })
            .HasPrincipalKey<LoanApplication>(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<LoanApplicationDisbursementRequest>().WithMany()
            .HasForeignKey(x => new { x.DisbursementRequestId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ChartOfAccount>().WithMany()
            .HasForeignKey(x => new { x.LoanReceivableAccountId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ChartOfAccount>().WithMany()
            .HasForeignKey(x => new { x.FundingAccountId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TellerSession>().WithMany()
            .HasForeignKey(x => new { x.TellerSessionId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<JournalPosting>().WithMany()
            .HasForeignKey(x => new { x.JournalPostingId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
