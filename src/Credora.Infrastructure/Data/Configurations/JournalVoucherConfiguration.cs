using Credora.Domain.Accounting;
using Credora.Domain.Organizations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrganizationEntity = Credora.Domain.Organizations.Organization;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class JournalVoucherConfiguration : IEntityTypeConfiguration<JournalVoucher>
{
    public void Configure(EntityTypeBuilder<JournalVoucher> builder)
    {
        builder.ToTable("journal_vouchers");
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.Id, x.OrganizationId });
        builder.Property(x => x.Description).HasMaxLength(300).IsRequired();
        builder.Property(x => x.Reference).HasMaxLength(100);
        builder.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.ReversalReason).HasMaxLength(500);
        builder.HasIndex(x => new { x.OrganizationId, x.TransactionDate });
        builder.HasIndex(x => new { x.OrganizationId, x.BranchId });
        builder.HasOne<Branch>().WithMany()
            .HasForeignKey(x => new { x.BranchId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.OrganizationId, x.ReversalOfPostingId })
            .IsUnique()
            .HasFilter("\"ReversalOfPostingId\" IS NOT NULL");
        builder.HasOne(x => x.Posting).WithOne()
            .HasForeignKey<JournalPosting>(x => new { x.JournalVoucherId, x.OrganizationId })
            .HasPrincipalKey<JournalVoucher>(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.ReversalOfPosting).WithMany(x => x.ReversalVouchers)
            .HasForeignKey(x => new { x.ReversalOfPostingId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<OrganizationEntity>().WithMany()
            .HasForeignKey(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(x => x.Lines).WithOne()
            .HasForeignKey(x => new { x.JournalVoucherId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class JournalVoucherLineConfiguration : IEntityTypeConfiguration<JournalVoucherLine>
{
    public void Configure(EntityTypeBuilder<JournalVoucherLine> builder)
    {
        builder.ToTable("journal_voucher_lines");
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.Id, x.OrganizationId });
        builder.Property(x => x.Side).HasConversion<string>().HasMaxLength(10);
        builder.Property(x => x.Amount).HasPrecision(18, 4);
        builder.Property(x => x.Description).HasMaxLength(150);
        builder.HasOne(x => x.ChartOfAccount).WithMany()
            .HasForeignKey(x => new { x.ChartOfAccountId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<OrganizationEntity>().WithMany()
            .HasForeignKey(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class JournalPostingConfiguration : IEntityTypeConfiguration<JournalPosting>
{
    public void Configure(EntityTypeBuilder<JournalPosting> builder)
    {
        builder.ToTable("journal_postings");
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.Id, x.OrganizationId });
        builder.HasIndex(x => new { x.OrganizationId, x.JournalVoucherId }).IsUnique();
        builder.HasIndex(x => new { x.OrganizationId, x.IdempotencyKey }).IsUnique();
        builder.HasIndex(x => new { x.OrganizationId, x.PostingDate });
        builder.HasIndex(x => new { x.OrganizationId, x.BranchId });
        builder.HasOne<Branch>().WithMany()
            .HasForeignKey(x => new { x.BranchId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<OrganizationEntity>().WithMany()
            .HasForeignKey(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(x => x.Entries).WithOne()
            .HasForeignKey(x => new { x.JournalPostingId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class JournalLedgerEntryConfiguration : IEntityTypeConfiguration<JournalLedgerEntry>
{
    public void Configure(EntityTypeBuilder<JournalLedgerEntry> builder)
    {
        builder.ToTable("journal_ledger_entries");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Side).HasConversion<string>().HasMaxLength(10);
        builder.Property(x => x.Amount).HasPrecision(18, 4);
        builder.Property(x => x.Description).HasMaxLength(150);
        builder.HasIndex(x => new { x.OrganizationId, x.JournalVoucherLineId }).IsUnique();
        builder.HasIndex(x => new { x.OrganizationId, x.ChartOfAccountId });
        builder.HasIndex(x => new { x.OrganizationId, x.BranchId });
        builder.HasOne<Branch>().WithMany()
            .HasForeignKey(x => new { x.BranchId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<JournalVoucherLine>()
            .WithMany()
            .HasForeignKey(x => new { x.JournalVoucherLineId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ChartOfAccount>()
            .WithMany()
            .HasForeignKey(x => new { x.ChartOfAccountId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<OrganizationEntity>().WithMany()
            .HasForeignKey(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
