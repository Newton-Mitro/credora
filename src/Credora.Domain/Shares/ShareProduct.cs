using Credora.Domain.Common;

namespace Credora.Domain.Shares;

public sealed class ShareProduct : OrganizationScopedEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string ShareClass { get; set; } = string.Empty;
    public decimal UnitValue { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public decimal? MinimumSubscriptionUnits { get; set; }
    public decimal? MaximumSubscriptionUnits { get; set; }
    public bool? TransferAllowed { get; set; }
    public bool? RedemptionAllowed { get; set; }
    public int? MinimumHoldingPeriodDays { get; set; }
    public ShareDividendMethod? DividendMethod { get; set; }
    public decimal? DividendRatePercent { get; set; }
}

public enum ShareDividendMethod
{
    DeclaredRate,
    PatronageBased
}
