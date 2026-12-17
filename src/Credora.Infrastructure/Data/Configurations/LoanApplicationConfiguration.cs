using Credora.Domain.Customers;
using Credora.Domain.Loans;
using Credora.Domain.Organizations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class LoanApplicationConfiguration : IEntityTypeConfiguration<LoanApplication>
{
    public void Configure(EntityTypeBuilder<LoanApplication> builder)
    {
        builder.ToTable("loan_applications");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ApplicationNumber).HasMaxLength(50).IsRequired();
        builder.Property(x => x.RequestedAmount).HasPrecision(18, 4);
        builder.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Property(x => x.Purpose).HasMaxLength(1000);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Revision).IsConcurrencyToken();
        builder.HasAlternateKey(x => new { x.Id, x.OrganizationId });
        builder.HasIndex(x => new { x.OrganizationId, x.ApplicationNumber }).IsUnique();
        builder.HasIndex(x => new { x.OrganizationId, x.BranchId });
        builder.HasOne<Branch>().WithMany()
            .HasForeignKey(x => new { x.BranchId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Customer>().WithMany()
            .HasForeignKey(x => new { x.CustomerId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<LoanProduct>().WithMany()
            .HasForeignKey(x => new { x.LoanProductId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.LoanProductPolicyVersion).WithMany()
            .HasForeignKey(x => new { x.LoanProductPolicyVersionId, x.OrganizationId, x.LoanProductId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId, x.LoanProductId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
