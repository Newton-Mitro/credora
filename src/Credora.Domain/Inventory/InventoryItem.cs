using Credora.Domain.Common;

namespace Credora.Domain.Inventory;

public enum InventoryValuationMethod
{
    WeightedAverage,
    FirstInFirstOut
}

public sealed class InventoryItem : OrganizationScopedEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string UnitCode { get; set; } = string.Empty;
    public InventoryValuationMethod ValuationMethod { get; set; }
    public decimal UnitCost { get; set; }
    public decimal ReorderLevel { get; set; }
    public bool IsActive { get; set; } = true;
}
