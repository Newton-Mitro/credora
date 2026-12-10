using Credora.Domain.Loans;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class LoanProductPolicyVersionConfiguration : IEntityTypeConfiguration<LoanProductPolicyVersion>
{
    public void Configure(EntityTypeBuilder<LoanProductPolicyVersion> builder)
    {
        builder.ToTable("loan_product_policy_versions");
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.Id, x.OrganizationId, x.LoanProductId });
        builder.Property(x => x.AnnualRatePercent).HasPrecision(7, 4);
        builder.Property(x => x.ProcessingFeePercent).HasPrecision(7, 4);
        builder.Property(x => x.LateFeePercent).HasPrecision(7, 4);
        builder.Property(x => x.InterestCalculationMethod).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.RepaymentFrequency).HasConversion<string>().HasMaxLength(30);
        builder.HasIndex(x => new { x.OrganizationId, x.LoanProductId, x.EffectiveFrom }).IsUnique();
        builder.HasIndex(x => new { x.OrganizationId, x.LoanProductId })
            .IsUnique()
            .HasFilter("\"EffectiveTo\" IS NULL");
        builder.HasOne<LoanProduct>().WithMany()
            .HasForeignKey(x => new { x.LoanProductId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
