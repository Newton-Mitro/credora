using Credora.Domain.Inventory;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrganizationEntity = Credora.Domain.Organizations.Organization;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class InventoryPurchaseOrderConfiguration : IEntityTypeConfiguration<InventoryPurchaseOrder>
{
    public void Configure(EntityTypeBuilder<InventoryPurchaseOrder> builder)
    {
        builder.ToTable("inventory_purchase_orders");
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.Id, x.OrganizationId });
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Reference).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(500);
        builder.Property(x => x.RejectionReason).HasMaxLength(500);
        builder.Property(x => x.Revision).IsConcurrencyToken();
        builder.HasIndex(x => new { x.OrganizationId, x.IdempotencyKey }).IsUnique();
        builder.HasIndex(x => new { x.OrganizationId, x.Reference }).IsUnique();
        builder.HasIndex(x => new { x.OrganizationId, x.Status, x.RequestedAt });
        builder.HasOne<OrganizationEntity>()
            .WithMany()
            .HasForeignKey(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Supplier)
            .WithMany()
            .HasForeignKey(x => new { x.SupplierId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class InventoryPurchaseOrderLineConfiguration : IEntityTypeConfiguration<InventoryPurchaseOrderLine>
{
    public void Configure(EntityTypeBuilder<InventoryPurchaseOrderLine> builder)
    {
        builder.ToTable("inventory_purchase_order_lines");
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.Id, x.OrganizationId });
        builder.Property(x => x.Quantity).HasPrecision(18, 4);
        builder.Property(x => x.UnitPrice).HasPrecision(18, 4).IsRequired();
        builder.Property(x => x.LineAmount).HasPrecision(18, 4).IsRequired();
        builder.HasIndex(x => new { x.OrganizationId, x.PurchaseOrderId, x.InventoryItemId }).IsUnique();
        builder.HasOne<OrganizationEntity>()
            .WithMany()
            .HasForeignKey(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.PurchaseOrder)
            .WithMany(x => x.Lines)
            .HasForeignKey(x => new { x.PurchaseOrderId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Item)
            .WithMany()
            .HasForeignKey(x => new { x.InventoryItemId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(x =>
            x.HasCheckConstraint("CK_inventory_purchase_order_lines_quantity", "\"Quantity\" > 0"));
    }
}
