using Credora.Domain.Customers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class CustomerRelatedPartyConfiguration : IEntityTypeConfiguration<CustomerRelatedParty>
{
    public void Configure(EntityTypeBuilder<CustomerRelatedParty> builder)
    {
        builder.ToTable("customer_related_parties");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Relationship).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Email).HasMaxLength(256);
        builder.Property(x => x.Phone).HasMaxLength(30);
        builder.HasIndex(x => new { x.OrganizationId, x.CustomerId, x.PartyType });
        builder.HasOne<Customer>().WithMany()
            .HasForeignKey(x => new { x.CustomerId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Cascade);
    }
}
