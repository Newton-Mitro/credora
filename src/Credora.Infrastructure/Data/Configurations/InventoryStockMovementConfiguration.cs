using Credora.Domain.Inventory;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrganizationEntity = Credora.Domain.Organizations.Organization;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class InventoryStockMovementConfiguration : IEntityTypeConfiguration<InventoryStockMovement>
{
    public void Configure(EntityTypeBuilder<InventoryStockMovement> builder)
    {
        builder.ToTable("inventory_stock_movements");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Quantity).HasPrecision(18, 4);
        builder.Property(x => x.UnitCost).HasPrecision(18, 4).IsRequired();
        builder.Property(x => x.ValuationAmount).HasPrecision(18, 4).IsRequired();
        builder.Property(x => x.Reference).HasMaxLength(50).IsRequired();
        builder.Property(x => x.ExternalReference).HasMaxLength(200);
        builder.Property(x => x.Notes).HasMaxLength(500);
        builder.Property(x => x.RejectionReason).HasMaxLength(500);
        builder.Property(x => x.Revision).IsConcurrencyToken();
        builder.HasIndex(x => new { x.OrganizationId, x.IdempotencyKey }).IsUnique();
        builder.HasIndex(x => new { x.OrganizationId, x.Reference }).IsUnique();
        builder.HasIndex(x => new { x.OrganizationId, x.Status, x.RequestedAt });
        builder.HasIndex(x => new { x.OrganizationId, x.InventoryItemId, x.Status });
        builder.HasOne<OrganizationEntity>()
            .WithMany()
            .HasForeignKey(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Item)
            .WithMany()
            .HasForeignKey(x => new { x.InventoryItemId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.SourceLocation)
            .WithMany()
            .HasForeignKey(x => new { x.SourceLocationId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.DestinationLocation)
            .WithMany()
            .HasForeignKey(x => new { x.DestinationLocationId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Supplier)
            .WithMany()
            .HasForeignKey(x => new { x.SupplierId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.PurchaseOrderLine)
            .WithMany()
            .HasForeignKey(x => new { x.PurchaseOrderLineId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(x =>
        {
            x.HasCheckConstraint("CK_inventory_stock_movements_quantity", "\"Quantity\" > 0");
            x.HasCheckConstraint(
                "CK_inventory_stock_movements_locations",
                "(\"Type\" IN ('SupplierReceipt', 'AdjustmentIncrease', 'CustomerReturn') AND \"SourceLocationId\" IS NULL AND \"DestinationLocationId\" IS NOT NULL) OR " +
                "(\"Type\" IN ('Issue', 'AdjustmentDecrease', 'SupplierReturn') AND \"SourceLocationId\" IS NOT NULL AND \"DestinationLocationId\" IS NULL) OR " +
                "(\"Type\" = 'Transfer' AND \"SourceLocationId\" IS NOT NULL AND \"DestinationLocationId\" IS NOT NULL AND \"SourceLocationId\" <> \"DestinationLocationId\")");
        });
    }
}
