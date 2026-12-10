using Credora.Domain.Deposits;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class DepositProductPolicyVersionConfiguration : IEntityTypeConfiguration<DepositProductPolicyVersion>
{
    public void Configure(EntityTypeBuilder<DepositProductPolicyVersion> builder)
    {
        builder.ToTable("deposit_product_policy_versions");
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.Id, x.OrganizationId, x.DepositProductId });
        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.AnnualInterestRatePercent).HasPrecision(7, 4);
        builder.Property(x => x.InterestCalculationMethod).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.InterestCreditFrequency).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.MinimumBalance).HasPrecision(18, 4);
        builder.Property(x => x.MaximumBalance).HasPrecision(18, 4);
        builder.Property(x => x.MaturityInstruction).HasConversion<string>().HasMaxLength(40);
        builder.Property(x => x.EarlyWithdrawalPenaltyPercent).HasPrecision(7, 4);
        builder.HasIndex(x => new { x.OrganizationId, x.DepositProductId, x.EffectiveFrom }).IsUnique();
        builder.HasIndex(x => new { x.OrganizationId, x.DepositProductId })
            .IsUnique()
            .HasFilter("\"EffectiveTo\" IS NULL");
        builder.HasOne<DepositProduct>().WithMany()
            .HasForeignKey(x => new { x.DepositProductId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
