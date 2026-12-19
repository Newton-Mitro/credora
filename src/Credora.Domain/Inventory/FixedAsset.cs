using Credora.Domain.Common;

namespace Credora.Domain.Inventory;

public sealed class FixedAsset : OrganizationScopedEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? SerialNumber { get; set; }
    public Guid? LocationId { get; set; }
    public Guid AssetAccountId { get; set; }
    public Guid AccumulatedDepreciationAccountId { get; set; }
    public Guid DepreciationExpenseAccountId { get; set; }
    public decimal AcquisitionCost { get; set; }
    public decimal SalvageValue { get; set; }
    public decimal AccumulatedDepreciation { get; set; }
    public DateOnly PlacedInServiceDate { get; set; }
    public int UsefulLifeMonths { get; set; }
    public FixedAssetStatus Status { get; set; } = FixedAssetStatus.Active;
}

public enum FixedAssetStatus
{
    Active,
    Disposed,
    WrittenOff
}
