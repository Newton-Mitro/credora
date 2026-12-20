using Credora.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class OrganizationUserAssignmentRoleConfiguration : IEntityTypeConfiguration<OrganizationUserAssignmentRole>
{
    public void Configure(EntityTypeBuilder<OrganizationUserAssignmentRole> builder)
    {
        builder.ToTable("organization_user_assignment_roles");
        builder.HasKey(x => new { x.UserId, x.OrganizationId, x.RoleId });
        builder.HasOne(x => x.Assignment)
            .WithMany(x => x.RoleAssignments)
            .HasForeignKey(x => new { x.UserId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.UserId, x.OrganizationId })
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Role)
            .WithMany()
            .HasForeignKey(x => new { x.RoleId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
