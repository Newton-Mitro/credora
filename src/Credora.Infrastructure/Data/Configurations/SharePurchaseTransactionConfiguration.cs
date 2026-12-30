using Credora.Domain.Accounting;
using Credora.Domain.Organizations;
using Credora.Domain.Shares;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrganizationEntity = Credora.Domain.Organizations.Organization;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class SharePurchaseTransactionConfiguration : IEntityTypeConfiguration<SharePurchaseTransaction>
{
    public void Configure(EntityTypeBuilder<SharePurchaseTransaction> builder)
    {
        builder.ToTable("share_purchase_transactions", table =>
        {
            table.HasCheckConstraint("CK_share_purchase_transactions_units", "\"Units\" > 0");
            table.HasCheckConstraint("CK_share_purchase_transactions_amount", "\"Amount\" > 0");
            table.HasCheckConstraint(
                "CK_share_purchase_transactions_resolution",
                "(\"Status\" = 'PendingApproval' AND \"ResolvedAt\" IS NULL AND \"ResolvedById\" IS NULL AND \"JournalPostingId\" IS NULL AND \"RejectionReason\" IS NULL) OR " +
                "(\"Status\" = 'Posted' AND \"ResolvedAt\" IS NOT NULL AND \"ResolvedById\" IS NOT NULL AND \"JournalPostingId\" IS NOT NULL AND \"RejectionReason\" IS NULL) OR " +
                "(\"Status\" = 'Rejected' AND \"ResolvedAt\" IS NOT NULL AND \"ResolvedById\" IS NOT NULL AND \"JournalPostingId\" IS NULL AND \"RejectionReason\" IS NOT NULL)");
        });
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.Id, x.OrganizationId });
        builder.Property(x => x.Units).HasPrecision(18, 4);
        builder.Property(x => x.UnitValue).HasPrecision(18, 4);
        builder.Property(x => x.Amount).HasPrecision(18, 4);
        builder.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Reference).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(500);
        builder.Property(x => x.RejectionReason).HasMaxLength(500);
        builder.Property(x => x.Revision).IsConcurrencyToken();
        builder.HasIndex(x => new { x.OrganizationId, x.IdempotencyKey }).IsUnique();
        builder.HasIndex(x => new { x.OrganizationId, x.Reference }).IsUnique();
        builder.HasIndex(x => new { x.OrganizationId, x.JournalPostingId })
            .IsUnique()
            .HasFilter("\"JournalPostingId\" IS NOT NULL");
        builder.HasIndex(x => new { x.OrganizationId, x.TellerSessionId, x.Status });
        builder.HasOne(x => x.ShareAccount).WithMany()
            .HasForeignKey(x => new { x.ShareAccountId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.TellerSession).WithMany()
            .HasForeignKey(x => new { x.TellerSessionId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ChartOfAccount>().WithMany()
            .HasForeignKey(x => new { x.CashAccountId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ChartOfAccount>().WithMany()
            .HasForeignKey(x => new { x.ShareCapitalAccountId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.JournalPosting).WithMany()
            .HasForeignKey(x => new { x.JournalPostingId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<OrganizationEntity>().WithMany()
            .HasForeignKey(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
