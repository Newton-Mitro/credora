using Credora.Domain.Inventory;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class InventoryValuationLotConfiguration
    : IEntityTypeConfiguration<InventoryValuationLot>
{
    public void Configure(EntityTypeBuilder<InventoryValuationLot> builder)
    {
        builder.ToTable("inventory_valuation_lots");
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.Id, x.OrganizationId });
        builder.Property(x => x.Quantity).HasPrecision(18, 4).IsRequired();
        builder.Property(x => x.RemainingQuantity).HasPrecision(18, 4).IsRequired();
        builder.Property(x => x.UnitCost).HasPrecision(18, 4).IsRequired();
        builder.Property(x => x.ValuationAmount).HasPrecision(18, 4).IsRequired();
        builder.HasIndex(x => new { x.OrganizationId, x.InventoryItemId, x.StockLocationId, x.ReceivedAt });
        builder.HasIndex(x => new { x.OrganizationId, x.SourceMovementId }).IsUnique();
        builder.HasOne<InventoryItem>().WithMany()
            .HasForeignKey(x => new { x.InventoryItemId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<StockLocation>().WithMany()
            .HasForeignKey(x => new { x.StockLocationId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<InventoryPurchaseOrderLine>().WithMany()
            .HasForeignKey(x => new { x.PurchaseOrderLineId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<InventoryStockMovement>().WithMany()
            .HasForeignKey(x => new { x.SourceMovementId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
