using Credora.Domain.Inventory;

namespace Credora.Api.Contracts;

public sealed record CreateSupplierRequest(
    string Code,
    string Name,
    string? ContactName,
    string? Phone,
    string? Email,
    string? Address);

public sealed record CreateStockLocationRequest(
    string Code,
    string Name,
    string? Address);

public sealed record CreateInventoryItemRequest(
    string Code,
    string Name,
    string UnitCode,
    InventoryValuationMethod ValuationMethod,
    string UnitCost,
    string ReorderLevel);

public sealed record CreateInventoryStockMovementRequest(
    Guid InventoryItemId,
    InventoryStockMovementType Type,
    Guid? SourceLocationId,
    Guid? DestinationLocationId,
    Guid? SupplierId,
    string Quantity,
    Guid IdempotencyKey,
    string? ExternalReference,
    string? Notes,
    Guid? PurchaseOrderLineId = null);

public sealed record CreateInventoryPurchaseOrderRequest(
    Guid SupplierId,
    Guid IdempotencyKey,
    IReadOnlyList<CreateInventoryPurchaseOrderLineRequest> Lines,
    string? Notes);

public sealed record CreateInventoryPurchaseOrderLineRequest(
    Guid InventoryItemId,
    string Quantity,
    string UnitPrice);

public sealed record RejectInventoryStockMovementRequest(string Reason);
public sealed record RejectInventoryPurchaseOrderRequest(string Reason);

public sealed record InventoryPurchaseOrderLineResponse(
    Guid Id,
    Guid InventoryItemId,
    string ItemCode,
    string ItemName,
    string UnitCode,
    string OrderedQuantity,
    string UnitPrice,
    string LineAmount,
    string PendingReceiptQuantity,
    string ReceivedQuantity,
    string RemainingQuantity);

public sealed record InventoryPurchaseOrderResponse(
    Guid Id,
    Guid SupplierId,
    string SupplierCode,
    string SupplierName,
    string Reference,
    string? Notes,
    InventoryPurchaseOrderStatus Status,
    Guid RequestedById,
    DateTimeOffset RequestedAt,
    DateTimeOffset? ResolvedAt,
    Guid? ResolvedById,
    string? RejectionReason,
    int Revision,
    IReadOnlyList<InventoryPurchaseOrderLineResponse> Lines);

public sealed record OpenInventoryPurchaseOrderLineResponse(
    Guid PurchaseOrderLineId,
    Guid PurchaseOrderId,
    string PurchaseOrderReference,
    Guid SupplierId,
    string SupplierName,
    Guid InventoryItemId,
    string ItemCode,
    string ItemName,
    string UnitCode,
    string RemainingQuantity);

public sealed record InventoryStockMovementResponse(
    Guid Id,
    Guid InventoryItemId,
    string ItemCode,
    string ItemName,
    string UnitCode,
    InventoryStockMovementType Type,
    Guid? SourceLocationId,
    string? SourceLocationName,
    Guid? DestinationLocationId,
    string? DestinationLocationName,
    Guid? SupplierId,
    string? SupplierName,
    Guid? PurchaseOrderLineId,
    string? PurchaseOrderReference,
    string Quantity,
    string Reference,
    string? ExternalReference,
    string? Notes,
    InventoryStockMovementStatus Status,
    Guid RequestedById,
    DateTimeOffset RequestedAt,
    DateTimeOffset? ResolvedAt,
    Guid? ResolvedById,
    string? RejectionReason,
    int Revision,
    string UnitCost,
    string ValuationAmount,
    string? ResolvedByDisplayName = null);

public sealed record InventoryStockBalanceResponse(
    Guid InventoryItemId,
    string ItemCode,
    string ItemName,
    string UnitCode,
    Guid StockLocationId,
    string LocationCode,
    string LocationName,
    string Quantity);

public sealed record CreateFixedAssetRequest(
    string Code,
    string Name,
    string? SerialNumber,
    Guid? LocationId,
    Guid AssetAccountId,
    Guid AccumulatedDepreciationAccountId,
    Guid DepreciationExpenseAccountId,
    string AcquisitionCost,
    string SalvageValue,
    DateOnly PlacedInServiceDate,
    int UsefulLifeMonths);

public sealed record FixedAssetResponse(
    Guid Id,
    string Code,
    string Name,
    string? SerialNumber,
    Guid? LocationId,
    Guid AssetAccountId,
    Guid AccumulatedDepreciationAccountId,
    Guid DepreciationExpenseAccountId,
    string AcquisitionCost,
    string SalvageValue,
    string AccumulatedDepreciation,
    DateOnly PlacedInServiceDate,
    int UsefulLifeMonths,
    FixedAssetStatus Status);

public sealed record FixedAssetDepreciationRequest(
    DateOnly DepreciationDate,
    Guid IdempotencyKey);
