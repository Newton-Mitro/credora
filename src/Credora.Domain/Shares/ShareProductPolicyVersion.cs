using Credora.Domain.Common;

namespace Credora.Domain.Shares;

public sealed class ShareProductPolicyVersion : OrganizationScopedEntity
{
    public Guid ShareProductId { get; set; }
    public DateTimeOffset EffectiveFrom { get; private set; }
    public DateTimeOffset? EffectiveTo { get; private set; }
    public string ShareClass { get; private set; } = string.Empty;
    public decimal UnitValue { get; private set; }
    public decimal? MinimumSubscriptionUnits { get; private set; }
    public decimal? MaximumSubscriptionUnits { get; private set; }
    public bool? TransferAllowed { get; private set; }
    public bool? RedemptionAllowed { get; private set; }
    public int? MinimumHoldingPeriodDays { get; private set; }
    public ShareDividendMethod? DividendMethod { get; private set; }
    public decimal? DividendRatePercent { get; private set; }

    private ShareProductPolicyVersion()
    {
    }

    public static ShareProductPolicyVersion FromProduct(ShareProduct product, DateTimeOffset effectiveFrom) =>
        new()
        {
            OrganizationId = product.OrganizationId,
            ShareProductId = product.Id,
            EffectiveFrom = effectiveFrom,
            ShareClass = product.ShareClass,
            UnitValue = product.UnitValue,
            MinimumSubscriptionUnits = product.MinimumSubscriptionUnits,
            MaximumSubscriptionUnits = product.MaximumSubscriptionUnits,
            TransferAllowed = product.TransferAllowed,
            RedemptionAllowed = product.RedemptionAllowed,
            MinimumHoldingPeriodDays = product.MinimumHoldingPeriodDays,
            DividendMethod = product.DividendMethod,
            DividendRatePercent = product.DividendRatePercent
        };

    public bool Matches(ShareProduct product) =>
        ShareClass == product.ShareClass &&
        UnitValue == product.UnitValue &&
        MinimumSubscriptionUnits == product.MinimumSubscriptionUnits &&
        MaximumSubscriptionUnits == product.MaximumSubscriptionUnits &&
        TransferAllowed == product.TransferAllowed &&
        RedemptionAllowed == product.RedemptionAllowed &&
        MinimumHoldingPeriodDays == product.MinimumHoldingPeriodDays &&
        DividendMethod == product.DividendMethod &&
        DividendRatePercent == product.DividendRatePercent;

    public bool IsEffectiveAt(DateTimeOffset instant) =>
        EffectiveFrom <= instant && (!EffectiveTo.HasValue || instant < EffectiveTo.Value);

    public void CloseAt(DateTimeOffset effectiveTo)
    {
        if (EffectiveTo.HasValue || effectiveTo <= EffectiveFrom)
        {
            throw new InvalidOperationException("The policy version cannot be closed at that time.");
        }

        EffectiveTo = effectiveTo;
    }
}
