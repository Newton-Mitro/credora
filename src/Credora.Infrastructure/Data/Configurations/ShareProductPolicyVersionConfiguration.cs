using Credora.Domain.Shares;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class ShareProductPolicyVersionConfiguration : IEntityTypeConfiguration<ShareProductPolicyVersion>
{
    public void Configure(EntityTypeBuilder<ShareProductPolicyVersion> builder)
    {
        builder.ToTable("share_product_policy_versions");
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.Id, x.OrganizationId, x.ShareProductId });
        builder.Property(x => x.ShareClass).HasMaxLength(50).IsRequired();
        builder.Property(x => x.UnitValue).HasPrecision(18, 4);
        builder.Property(x => x.MinimumSubscriptionUnits).HasPrecision(18, 4);
        builder.Property(x => x.MaximumSubscriptionUnits).HasPrecision(18, 4);
        builder.Property(x => x.DividendMethod).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.DividendRatePercent).HasPrecision(7, 4);
        builder.HasIndex(x => new { x.OrganizationId, x.ShareProductId, x.EffectiveFrom }).IsUnique();
        builder.HasIndex(x => new { x.OrganizationId, x.ShareProductId })
            .IsUnique()
            .HasFilter("\"EffectiveTo\" IS NULL");
        builder.HasOne<ShareProduct>().WithMany()
            .HasForeignKey(x => new { x.ShareProductId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
