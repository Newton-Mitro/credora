using Credora.Domain.Shares;

namespace Credora.Api.Contracts;

public sealed record ShareProductResponse(
    Guid Id,
    string Code,
    string Name,
    string ShareClass,
    decimal UnitValue,
    string CurrencyCode,
    bool IsActive,
    decimal? MinimumSubscriptionUnits,
    decimal? MaximumSubscriptionUnits,
    bool? TransferAllowed,
    bool? RedemptionAllowed,
    int? MinimumHoldingPeriodDays,
    ShareDividendMethod? DividendMethod,
    decimal? DividendRatePercent,
    DateTimeOffset CreatedAt);
