using Credora.Domain.Memberships;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class ShareSubscriptionDecisionRecordConfiguration : IEntityTypeConfiguration<ShareSubscriptionDecisionRecord>
{
    public void Configure(EntityTypeBuilder<ShareSubscriptionDecisionRecord> builder)
    {
        builder.ToTable("share_subscription_decision_records");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Decision).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(1000).IsRequired();
    }
}
