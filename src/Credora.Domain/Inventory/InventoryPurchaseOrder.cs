using Credora.Domain.Common;

namespace Credora.Domain.Inventory;

public sealed class InventoryPurchaseOrder : OrganizationScopedEntity
{
    public Guid SupplierId { get; set; }
    public Guid IdempotencyKey { get; set; }
    public string Reference { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public InventoryPurchaseOrderStatus Status { get; private set; } =
        InventoryPurchaseOrderStatus.PendingApproval;
    public Guid RequestedById { get; set; }
    public DateTimeOffset RequestedAt { get; set; }
    public DateTimeOffset? ResolvedAt { get; private set; }
    public Guid? ResolvedById { get; private set; }
    public string? RejectionReason { get; private set; }
    public int Revision { get; private set; }
    public Supplier? Supplier { get; set; }
    public ICollection<InventoryPurchaseOrderLine> Lines { get; set; } = [];

    public void Approve(Guid approverUserId, DateTimeOffset resolvedAt)
    {
        if (Status != InventoryPurchaseOrderStatus.PendingApproval)
            throw new InvalidOperationException("Only a pending purchase order can be approved.");
        if (approverUserId == Guid.Empty || approverUserId == RequestedById)
            throw new InvalidOperationException("A different staff member must approve the purchase order.");

        Status = InventoryPurchaseOrderStatus.Approved;
        ResolvedAt = resolvedAt;
        ResolvedById = approverUserId;
        Revision++;
    }

    public void Reject(Guid approverUserId, DateTimeOffset resolvedAt, string reason)
    {
        if (Status != InventoryPurchaseOrderStatus.PendingApproval)
            throw new InvalidOperationException("Only a pending purchase order can be rejected.");
        if (approverUserId == Guid.Empty || approverUserId == RequestedById)
            throw new InvalidOperationException("A different staff member must reject the purchase order.");
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 500)
            throw new InvalidOperationException("A rejection reason is required and cannot exceed 500 characters.");

        Status = InventoryPurchaseOrderStatus.Rejected;
        ResolvedAt = resolvedAt;
        ResolvedById = approverUserId;
        RejectionReason = reason.Trim();
        Revision++;
    }
}

public sealed class InventoryPurchaseOrderLine : OrganizationScopedEntity
{
    public Guid PurchaseOrderId { get; set; }
    public Guid InventoryItemId { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineAmount { get; set; }
    public InventoryPurchaseOrder? PurchaseOrder { get; set; }
    public InventoryItem? Item { get; set; }
}

public enum InventoryPurchaseOrderStatus
{
    PendingApproval,
    Approved,
    Rejected
}
