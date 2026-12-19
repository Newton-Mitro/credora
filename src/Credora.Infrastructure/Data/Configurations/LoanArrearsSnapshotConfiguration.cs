using Credora.Domain.Loans;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class LoanArrearsSnapshotConfiguration
    : IEntityTypeConfiguration<LoanArrearsSnapshot>
{
    public void Configure(EntityTypeBuilder<LoanArrearsSnapshot> builder)
    {
        builder.ToTable("loan_arrears_snapshots");
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.Id, x.OrganizationId });
        builder.Property(x => x.PrincipalOverdue).HasPrecision(18, 4).IsRequired();
        builder.Property(x => x.InterestOverdue).HasPrecision(18, 4).IsRequired();
        builder.Property(x => x.ChargesOverdue).HasPrecision(18, 4).IsRequired();
        builder.Property(x => x.ArrearsBucket).HasMaxLength(30).IsRequired();
        builder.HasIndex(x => new { x.OrganizationId, x.LoanAccountId, x.SnapshotDate }).IsUnique();
        builder.HasIndex(x => new { x.OrganizationId, x.SnapshotDate, x.ArrearsBucket });
        builder.HasOne<LoanAccount>().WithMany()
            .HasForeignKey(x => new { x.LoanAccountId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<LoanApplication>().WithMany()
            .HasForeignKey(x => new { x.LoanApplicationId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
