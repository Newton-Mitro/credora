using Credora.Domain.Organizations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrganizationEntity = Credora.Domain.Organizations.Organization;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class TellerSessionConfiguration : IEntityTypeConfiguration<TellerSession>
{
    public void Configure(EntityTypeBuilder<TellerSession> builder)
    {
        builder.ToTable("teller_sessions");
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.Id, x.OrganizationId });
        builder.Property(x => x.OpeningCash).HasPrecision(18, 4);
        builder.Property(x => x.ClosingCash).HasPrecision(18, 4);
        builder.Property(x => x.CashVariance).HasPrecision(18, 4);
        builder.Property(x => x.VarianceReason).HasMaxLength(500);
        builder.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.HasIndex(x => new { x.OrganizationId, x.BranchBusinessDayId, x.TellerUserId }).IsUnique();
        builder.HasIndex(x => new { x.OrganizationId, x.TellerUserId })
            .IsUnique()
            .HasFilter("\"IsClosed\" = FALSE");
        builder.HasOne(x => x.BranchBusinessDay).WithMany()
            .HasForeignKey(x => new { x.BranchBusinessDayId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<OrganizationEntity>().WithMany()
            .HasForeignKey(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
