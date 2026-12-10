using Credora.Domain.Deposits;
using Credora.Domain.Accounting;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrganizationEntity = Credora.Domain.Organizations.Organization;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class DepositProductConfiguration : IEntityTypeConfiguration<DepositProduct>
{
    public void Configure(EntityTypeBuilder<DepositProduct> builder)
    {
        builder.ToTable("deposit_products");
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.Id, x.OrganizationId });
        builder.Property(x => x.Code).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Property(x => x.AnnualInterestRatePercent).HasPrecision(7, 4);
        builder.Property(x => x.InterestCalculationMethod).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.InterestCreditFrequency).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.MinimumBalance).HasPrecision(18, 4);
        builder.Property(x => x.MaximumBalance).HasPrecision(18, 4);
        builder.Property(x => x.MaturityInstruction).HasConversion<string>().HasMaxLength(40);
        builder.Property(x => x.EarlyWithdrawalPenaltyPercent).HasPrecision(7, 4);
        builder.HasIndex(x => new { x.OrganizationId, x.Code }).IsUnique();
        builder.HasOne<ChartOfAccount>().WithMany()
            .HasForeignKey(x => new { x.DepositLiabilityAccountId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<OrganizationEntity>().WithMany()
            .HasForeignKey(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
