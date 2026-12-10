using Credora.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class MfaEmailOtpChallengeConfiguration : IEntityTypeConfiguration<MfaEmailOtpChallenge>
{
    public void Configure(EntityTypeBuilder<MfaEmailOtpChallenge> builder)
    {
        builder.ToTable("MfaEmailOtpChallenges");
        builder.HasKey(x => x.UserId);
        builder.Property(x => x.CodeHash).HasMaxLength(64).IsRequired();
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.HasOne<CredoraUser>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
