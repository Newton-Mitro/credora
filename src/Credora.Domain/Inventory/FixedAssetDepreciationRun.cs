using Credora.Domain.Common;

namespace Credora.Domain.Inventory;

public sealed class FixedAssetDepreciationRun : OrganizationScopedEntity
{
    public Guid FixedAssetId { get; set; }
    public DateOnly DepreciationDate { get; set; }
    public decimal Amount { get; set; }
    public Guid IdempotencyKey { get; set; }
    public FixedAssetDepreciationStatus Status { get; set; } =
        FixedAssetDepreciationStatus.Pending;
    public Guid? JournalPostingId { get; set; }
    public Guid RecordedByUserId { get; set; }
    public DateTimeOffset RecordedAt { get; set; }
}

public enum FixedAssetDepreciationStatus
{
    Pending,
    Posted,
    Reversed
}
