using Credora.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class OrganizationUserAssignmentConfiguration : IEntityTypeConfiguration<OrganizationUserAssignment>
{
    public void Configure(EntityTypeBuilder<OrganizationUserAssignment> builder)
    {
        builder.ToTable("organization_user_assignments");
        builder.HasKey(x => new { x.UserId, x.OrganizationId });
        builder.HasIndex(x => new { x.OrganizationId, x.RoleId });
        builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Role).WithMany()
            .HasForeignKey(x => new { x.RoleId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Credora.Domain.Organizations.Branch>()
            .WithMany()
            .HasForeignKey(x => new { x.BranchId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
