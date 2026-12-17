using Credora.Domain.Accounting;
using Credora.Domain.Loans;
using Credora.Domain.Organizations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class LoanApplicationDisbursementRequestConfiguration :
    IEntityTypeConfiguration<LoanApplicationDisbursementRequest>
{
    public void Configure(EntityTypeBuilder<LoanApplicationDisbursementRequest> builder)
    {
        builder.ToTable("loan_application_disbursement_requests");
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.Id, x.OrganizationId });
        builder.Property(x => x.Amount).HasPrecision(18, 4).IsRequired();
        builder.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Property(x => x.Channel).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.BankTransferReference).HasMaxLength(200);
        builder.Property(x => x.Notes).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.RejectionReason).HasMaxLength(500);
        builder.HasIndex(x => new { x.OrganizationId, x.IdempotencyKey }).IsUnique();
        builder.HasIndex(x => new { x.OrganizationId, x.LoanApplicationId })
            .IsUnique()
            .HasFilter("\"Status\" = 'Pending'");
        builder.HasIndex(x => new { x.OrganizationId, x.JournalPostingId })
            .IsUnique()
            .HasFilter("\"JournalPostingId\" IS NOT NULL");
        builder.HasOne<LoanApplication>().WithMany(x => x.DisbursementRequests)
            .HasForeignKey(x => new { x.LoanApplicationId, x.OrganizationId })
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
