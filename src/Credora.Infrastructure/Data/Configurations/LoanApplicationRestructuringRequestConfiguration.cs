using Credora.Domain.Loans;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class LoanApplicationRestructuringRequestConfiguration
    : IEntityTypeConfiguration<LoanApplicationRestructuringRequest>
{
    public void Configure(EntityTypeBuilder<LoanApplicationRestructuringRequest> builder)
    {
        builder.ToTable("loan_application_restructuring_requests");
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.Id, x.OrganizationId });
        builder.Property(x => x.RequestNotes).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.ReplacementPrincipalAmount).HasPrecision(18, 4);
        builder.Property(x => x.ApprovalNotes).HasMaxLength(1000);
        builder.HasIndex(x => new { x.OrganizationId, x.LoanApplicationId, x.RequestedAt });
        builder.HasIndex(x => new { x.OrganizationId, x.LoanApplicationId, x.IdempotencyKey }).IsUnique();
        builder.HasOne<LoanApplication>().WithMany(x => x.RestructuringRequests)
            .HasForeignKey(x => new { x.LoanApplicationId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
