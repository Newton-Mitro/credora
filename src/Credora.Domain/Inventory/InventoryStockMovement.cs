using Credora.Domain.Common;

namespace Credora.Domain.Inventory;

public sealed class InventoryStockMovement : OrganizationScopedEntity
{
    public Guid InventoryItemId { get; set; }
    public Guid? SourceLocationId { get; set; }
    public Guid? DestinationLocationId { get; set; }
    public Guid? SupplierId { get; set; }
    public Guid? PurchaseOrderLineId { get; set; }
    public InventoryStockMovementType Type { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitCost { get; set; }
    public decimal ValuationAmount { get; set; }
    public Guid IdempotencyKey { get; set; }
    public string Reference { get; set; } = string.Empty;
    public string? ExternalReference { get; set; }
    public string? Notes { get; set; }
    public InventoryStockMovementStatus Status { get; private set; } = InventoryStockMovementStatus.PendingApproval;
    public Guid RequestedById { get; set; }
    public DateTimeOffset RequestedAt { get; set; }
    public DateTimeOffset? ResolvedAt { get; private set; }
    public Guid? ResolvedById { get; private set; }
    public string? RejectionReason { get; private set; }
    public DateTimeOffset? PostedAt { get; private set; }
    public int Revision { get; private set; }
    public InventoryItem? Item { get; set; }
    public StockLocation? SourceLocation { get; set; }
    public StockLocation? DestinationLocation { get; set; }
    public Supplier? Supplier { get; set; }
    public InventoryPurchaseOrderLine? PurchaseOrderLine { get; set; }

    public void Approve(Guid approverUserId, DateTimeOffset resolvedAt)
    {
        if (Status != InventoryStockMovementStatus.PendingApproval)
        {
            throw new InvalidOperationException("Only a pending stock movement can be approved.");
        }
        if (approverUserId == Guid.Empty || approverUserId == RequestedById)
        {
            throw new InvalidOperationException("A different staff member must approve the stock movement.");
        }

        Status = InventoryStockMovementStatus.Posted;
        ResolvedAt = resolvedAt;
        ResolvedById = approverUserId;
        PostedAt = resolvedAt;
        Revision++;
    }

    public void Reject(Guid approverUserId, DateTimeOffset resolvedAt, string reason)
    {
        if (Status != InventoryStockMovementStatus.PendingApproval)
        {
            throw new InvalidOperationException("Only a pending stock movement can be rejected.");
        }
        if (approverUserId == Guid.Empty || approverUserId == RequestedById)
        {
            throw new InvalidOperationException("A different staff member must reject the stock movement.");
        }
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 500)
        {
            throw new InvalidOperationException("A rejection reason is required and cannot exceed 500 characters.");
        }

        Status = InventoryStockMovementStatus.Rejected;
        ResolvedAt = resolvedAt;
        ResolvedById = approverUserId;
        RejectionReason = reason.Trim();
        Revision++;
    }
}

public enum InventoryStockMovementType
{
    SupplierReceipt,
    Issue,
    Transfer,
    AdjustmentIncrease,
    AdjustmentDecrease,
    SupplierReturn,
    CustomerReturn
}

public enum InventoryStockMovementStatus
{
    PendingApproval,
    Posted,
    Rejected
}

public static class InventoryStockBalanceCalculator
{
    public static IReadOnlyDictionary<(Guid ItemId, Guid LocationId), decimal> Calculate(
        IEnumerable<InventoryStockMovement> movements)
    {
        var balances = new Dictionary<(Guid ItemId, Guid LocationId), decimal>();
        foreach (var movement in movements
                     .Where(x => x.Status == InventoryStockMovementStatus.Posted && x.PostedAt.HasValue)
                     .OrderBy(x => x.PostedAt)
                     .ThenBy(x => x.Id))
        {
            foreach (var (locationId, delta) in GetDeltas(movement))
            {
                var key = (movement.InventoryItemId, locationId);
                balances[key] = balances.GetValueOrDefault(key) + delta;
            }
        }
        return balances;
    }

    public static string? ValidateCanPost(
        InventoryStockMovement movement,
        IReadOnlyDictionary<(Guid ItemId, Guid LocationId), decimal> balances)
    {
        foreach (var (locationId, delta) in GetDeltas(movement).Where(x => x.Delta < 0))
        {
            var balance = balances.GetValueOrDefault((movement.InventoryItemId, locationId));
            if (balance + delta < 0m)
            {
                return "The movement would make stock negative at the source location.";
            }
        }
        return null;
    }

    private static IReadOnlyList<(Guid LocationId, decimal Delta)> GetDeltas(
        InventoryStockMovement movement)
    {
        var quantity = movement.Quantity;
        return movement.Type switch
        {
            InventoryStockMovementType.SupplierReceipt or
                InventoryStockMovementType.AdjustmentIncrease or
                InventoryStockMovementType.CustomerReturn when movement.DestinationLocationId.HasValue =>
                [(movement.DestinationLocationId.Value, quantity)],
            InventoryStockMovementType.Issue or
                InventoryStockMovementType.AdjustmentDecrease or
                InventoryStockMovementType.SupplierReturn when movement.SourceLocationId.HasValue =>
                [(movement.SourceLocationId.Value, -quantity)],
            InventoryStockMovementType.Transfer when
                movement.SourceLocationId.HasValue && movement.DestinationLocationId.HasValue =>
                [
                    (movement.SourceLocationId.Value, -quantity),
                    (movement.DestinationLocationId.Value, quantity)
                ],
            _ => []
        };
    }
}
