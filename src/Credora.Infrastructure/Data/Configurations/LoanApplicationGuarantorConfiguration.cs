using Credora.Domain.Customers;
using Credora.Domain.Loans;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class LoanApplicationGuarantorConfiguration : IEntityTypeConfiguration<LoanApplicationGuarantor>
{
    public void Configure(EntityTypeBuilder<LoanApplicationGuarantor> builder)
    {
        builder.ToTable("loan_application_guarantors");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Relationship).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(1000);
        builder.HasIndex(x => new { x.OrganizationId, x.LoanApplicationId, x.CreatedAt });
        builder.HasOne<LoanApplication>().WithMany(x => x.Guarantors)
            .HasForeignKey(x => new { x.LoanApplicationId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Customer>().WithMany()
            .HasForeignKey(x => new { x.GuarantorCustomerId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
