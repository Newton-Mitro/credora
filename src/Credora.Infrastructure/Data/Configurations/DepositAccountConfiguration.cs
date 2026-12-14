using Credora.Domain.Customers;
using Credora.Domain.Deposits;
using Credora.Domain.Organizations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class DepositAccountConfiguration : IEntityTypeConfiguration<DepositAccount>
{
    public void Configure(EntityTypeBuilder<DepositAccount> builder)
    {
        builder.ToTable("deposit_accounts");
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.Id, x.OrganizationId });
        builder.HasAlternateKey(x => new { x.Id, x.OrganizationId, x.DepositProductId });
        builder.Property(x => x.AccountReference).HasMaxLength(40).IsRequired();
        builder.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Property(x => x.OpeningBalance).HasPrecision(18, 4);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Revision).IsConcurrencyToken();
        builder.HasIndex(x => new { x.OrganizationId, x.AccountReference }).IsUnique();
        builder.HasIndex(x => new { x.OrganizationId, x.CustomerId, x.CreatedAt });
        builder.HasIndex(x => new { x.OrganizationId, x.Status, x.CreatedAt });
        builder.HasIndex(x => new { x.OrganizationId, x.BranchId });
        builder.HasOne<Branch>().WithMany()
            .HasForeignKey(x => new { x.BranchId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Customer).WithMany()
            .HasForeignKey(x => new { x.CustomerId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Product).WithMany()
            .HasForeignKey(x => new { x.DepositProductId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.PolicyVersion).WithMany()
            .HasForeignKey(x => new { x.DepositProductPolicyVersionId, x.OrganizationId, x.DepositProductId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId, x.DepositProductId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
