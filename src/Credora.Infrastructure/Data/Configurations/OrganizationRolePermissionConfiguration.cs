using Credora.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class OrganizationRolePermissionConfiguration : IEntityTypeConfiguration<OrganizationRolePermission>
{
    public void Configure(EntityTypeBuilder<OrganizationRolePermission> builder)
    {
        builder.ToTable("organization_role_permissions");
        builder.HasKey(x => new { x.OrganizationId, x.RoleId, x.PermissionCode });
        builder.Property(x => x.PermissionCode).HasMaxLength(100).IsRequired();
        builder.HasOne<OrganizationRole>().WithMany(x => x.Permissions)
            .HasForeignKey(x => new { x.RoleId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Cascade);
    }
}
