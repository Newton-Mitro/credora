using Credora.Domain.Memberships;
using Credora.Domain.Shares;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class ShareSubscriptionConfiguration : IEntityTypeConfiguration<ShareSubscription>
{
    public void Configure(EntityTypeBuilder<ShareSubscription> builder)
    {
        builder.ToTable("share_subscriptions");
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.Id, x.OrganizationId });
        builder.Property(x => x.Units).HasPrecision(18, 4);
        builder.Property(x => x.UnitValue).HasPrecision(18, 4);
        builder.Property(x => x.TotalValue).HasPrecision(18, 4);
        builder.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.DecisionNotes).HasMaxLength(1000);
        builder.Property(x => x.Revision).IsConcurrencyToken();
        builder.HasIndex(x => new { x.OrganizationId, x.MembershipApplicationId, x.CreatedAt });
        builder.HasOne<MembershipApplication>().WithMany(x => x.ShareSubscriptions)
            .HasForeignKey(x => new { x.MembershipApplicationId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.ShareProduct).WithMany().HasForeignKey(x => new { x.ShareProductId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.ShareProductPolicyVersion).WithMany()
            .HasForeignKey(x => new { x.ShareProductPolicyVersionId, x.OrganizationId, x.ShareProductId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId, x.ShareProductId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.DecisionRecord).WithOne()
            .HasForeignKey<ShareSubscriptionDecisionRecord>(x => new { x.ShareSubscriptionId, x.OrganizationId })
            .HasPrincipalKey<ShareSubscription>(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
