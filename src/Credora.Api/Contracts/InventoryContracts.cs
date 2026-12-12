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
