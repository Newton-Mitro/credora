using Credora.Domain.Customers;
using Credora.Domain.Memberships;
using Credora.Domain.Organizations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrganizationEntity = Credora.Domain.Organizations.Organization;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class MemberConfiguration : IEntityTypeConfiguration<Member>
{
    public void Configure(EntityTypeBuilder<Member> builder)
    {
        builder.ToTable("members");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.MemberNumber).HasMaxLength(50).IsRequired();
        builder.HasIndex(x => new { x.OrganizationId, x.MemberNumber }).IsUnique();
        builder.HasIndex(x => new { x.OrganizationId, x.CustomerId }).IsUnique();
        builder.HasOne(x => x.Customer).WithMany()
            .HasForeignKey(x => new { x.CustomerId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<OrganizationEntity>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
    }
}
