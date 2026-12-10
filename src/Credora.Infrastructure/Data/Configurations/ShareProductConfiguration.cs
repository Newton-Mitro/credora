using Credora.Domain.Organizations;
using Credora.Domain.Shares;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrganizationEntity = Credora.Domain.Organizations.Organization;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class ShareProductConfiguration : IEntityTypeConfiguration<ShareProduct>
{
    public void Configure(EntityTypeBuilder<ShareProduct> builder)
    {
        builder.ToTable("share_products");
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.Id, x.OrganizationId });
        builder.Property(x => x.Code).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.Property(x => x.ShareClass).HasMaxLength(50).IsRequired();
        builder.Property(x => x.UnitValue).HasPrecision(18, 4);
        builder.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Property(x => x.MinimumSubscriptionUnits).HasPrecision(18, 4);
        builder.Property(x => x.MaximumSubscriptionUnits).HasPrecision(18, 4);
        builder.Property(x => x.DividendMethod).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.DividendRatePercent).HasPrecision(7, 4);
        builder.HasIndex(x => new { x.OrganizationId, x.Code }).IsUnique();
        builder.HasOne<OrganizationEntity>().WithMany()
            .HasForeignKey(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
