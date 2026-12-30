using Credora.Domain.Customers;
using Credora.Domain.Deposits;
using Credora.Domain.Loans;
using Credora.Domain.Shares;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class LoanApplicationCollateralConfiguration : IEntityTypeConfiguration<LoanApplicationCollateral>
{
    public void Configure(EntityTypeBuilder<LoanApplicationCollateral> builder)
    {
        builder.ToTable("loan_application_collateral");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Type).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(1000);
        builder.Property(x => x.Source)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired()
            .HasDefaultValue(LoanApplicationCollateralSource.Other);
        builder.Property(x => x.PledgedAmount).HasPrecision(18, 4);
        builder.Property(x => x.PledgedCurrencyCode).HasMaxLength(3);
        builder.Property(x => x.ReleaseNotes).HasMaxLength(1000);
        builder.HasIndex(x => new { x.OrganizationId, x.LoanApplicationId, x.CreatedAt });
        builder.HasIndex(x => new { x.OrganizationId, x.ShareAccountId, x.ReleasedAt });
        builder.HasIndex(x => new { x.OrganizationId, x.DepositAccountId, x.ReleasedAt });
        builder.HasOne<LoanApplication>().WithMany(x => x.Collateral)
            .HasForeignKey(x => new { x.LoanApplicationId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ShareAccount>().WithMany()
            .HasForeignKey(x => new { x.ShareAccountId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<DepositAccount>().WithMany()
            .HasForeignKey(x => new { x.DepositAccountId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Customer>().WithMany()
            .HasForeignKey(x => new { x.OwnerCustomerId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
