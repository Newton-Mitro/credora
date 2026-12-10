using Credora.Domain.Customers;
using Credora.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class CustomerKycReviewConfiguration : IEntityTypeConfiguration<CustomerKycReview>
{
    public void Configure(EntityTypeBuilder<CustomerKycReview> builder)
    {
        builder.ToTable("customer_kyc_reviews");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Decision).HasConversion<string>().HasMaxLength(40).IsRequired();
        builder.Property(x => x.EvidenceSummary).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(1000);
        builder.HasIndex(x => new { x.OrganizationId, x.CustomerId, x.ReviewedAt });
        builder.HasOne<Customer>().WithMany()
            .HasForeignKey(x => new { x.CustomerId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<CredoraUser>().WithMany()
            .HasForeignKey(x => x.ReviewerUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
