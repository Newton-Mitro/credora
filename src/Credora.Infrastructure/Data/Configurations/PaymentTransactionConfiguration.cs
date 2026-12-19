using Credora.Domain.Payments;
using Credora.Domain.Customers;
using Credora.Domain.Deposits;
using Credora.Domain.Organizations;
using Credora.Domain.Accounting;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class PaymentTransactionConfiguration : IEntityTypeConfiguration<PaymentTransaction>
{
    public void Configure(EntityTypeBuilder<PaymentTransaction> builder)
    {
        builder.ToTable("payment_transactions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Amount).HasPrecision(18, 4);
        builder.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Property(x => x.Reference).HasMaxLength(50).IsRequired();
        builder.Property(x => x.ProviderName).HasMaxLength(100);
        builder.Property(x => x.ProviderReference).HasMaxLength(200);
        builder.Property(x => x.CallbackKey).HasMaxLength(200);
        builder.Property(x => x.Method).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.Notes).HasMaxLength(500);
        builder.Property(x => x.RejectionReason).HasMaxLength(500);
        builder.Property(x => x.ReconciliationReference).HasMaxLength(200);
        builder.Property(x => x.CallbackStatus).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.CallbackPayloadHash).HasMaxLength(64);
        builder.Property(x => x.RefundedAmount).HasPrecision(18, 4).IsRequired();
        builder.HasIndex(x => new { x.OrganizationId, x.IdempotencyKey }).IsUnique();
        builder.HasIndex(x => new { x.OrganizationId, x.ProviderReference }).IsUnique()
            .HasFilter("\"ProviderReference\" IS NOT NULL");
        builder.HasIndex(x => new { x.OrganizationId, x.Reference }).IsUnique();
        builder.HasIndex(x => new { x.OrganizationId, x.Status });
        builder.ToTable(x => x.HasCheckConstraint(
            "CK_payment_transactions_amount",
            "\"Amount\" > 0"));
        builder.HasOne(x => x.Organization)
            .WithMany()
            .HasForeignKey(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Customer)
            .WithMany()
            .HasForeignKey(x => new { x.CustomerId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.DepositAccount)
            .WithMany()
            .HasForeignKey(x => new { x.DepositAccountId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ChartOfAccount>()
            .WithMany()
            .HasForeignKey(x => new { x.SettlementFundingAccountId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ChartOfAccount>()
            .WithMany()
            .HasForeignKey(x => new { x.DepositLiabilityAccountId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Credora.Domain.Accounting.JournalPosting>()
            .WithMany()
            .HasForeignKey(x => new { x.SettlementJournalPostingId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Credora.Domain.Accounting.JournalPosting>()
            .WithMany()
            .HasForeignKey(x => new { x.RefundReversalJournalPostingId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Credora.Domain.Accounting.JournalPosting>()
            .WithMany()
            .HasForeignKey(x => new { x.RefundReversalJournalPostingId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
