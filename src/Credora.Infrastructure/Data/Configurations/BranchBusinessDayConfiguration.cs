using Credora.Domain.Organizations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrganizationEntity = Credora.Domain.Organizations.Organization;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class BranchBusinessDayConfiguration : IEntityTypeConfiguration<BranchBusinessDay>
{
    public void Configure(EntityTypeBuilder<BranchBusinessDay> builder)
    {
        builder.ToTable("branch_business_days");
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.Id, x.OrganizationId });
        builder.Property(x => x.ExpectedCashTotal).HasPrecision(18, 4);
        builder.Property(x => x.CountedCashTotal).HasPrecision(18, 4);
        builder.Property(x => x.CashVarianceTotal).HasPrecision(18, 4);
        builder.Property(x => x.CashVarianceAcknowledgementReason).HasMaxLength(500);
        builder.HasIndex(x => new { x.OrganizationId, x.BranchId, x.BusinessDate }).IsUnique();
        builder.HasIndex(x => new { x.OrganizationId, x.BranchId })
            .IsUnique()
            .HasFilter("\"IsClosed\" = FALSE");
        builder.HasOne(x => x.Branch).WithMany()
            .HasForeignKey(x => new { x.BranchId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<OrganizationEntity>().WithMany()
            .HasForeignKey(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
