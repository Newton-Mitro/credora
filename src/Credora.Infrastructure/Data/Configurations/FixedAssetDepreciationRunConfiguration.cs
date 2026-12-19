using Credora.Domain.Inventory;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class FixedAssetDepreciationRunConfiguration
    : IEntityTypeConfiguration<FixedAssetDepreciationRun>
{
    public void Configure(EntityTypeBuilder<FixedAssetDepreciationRun> builder)
    {
        builder.ToTable("fixed_asset_depreciation_runs");
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.Id, x.OrganizationId });
        builder.Property(x => x.Amount).HasPrecision(18, 4).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.HasIndex(x => new { x.OrganizationId, x.FixedAssetId, x.DepreciationDate }).IsUnique();
        builder.HasIndex(x => new { x.OrganizationId, x.IdempotencyKey }).IsUnique();
        builder.HasOne<FixedAsset>().WithMany()
            .HasForeignKey(x => new { x.FixedAssetId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
