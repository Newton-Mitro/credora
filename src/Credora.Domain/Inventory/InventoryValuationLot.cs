using Credora.Domain.Common;

namespace Credora.Domain.Inventory;

public sealed class InventoryValuationLot : OrganizationScopedEntity
{
    public Guid InventoryItemId { get; set; }
    public Guid? StockLocationId { get; set; }
    public Guid? PurchaseOrderLineId { get; set; }
    public Guid SourceMovementId { get; set; }
    public decimal Quantity { get; set; }
    public decimal RemainingQuantity { get; set; }
    public decimal UnitCost { get; set; }
    public decimal ValuationAmount { get; set; }
    public DateTimeOffset ReceivedAt { get; set; }
}
