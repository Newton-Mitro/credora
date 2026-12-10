using Credora.Domain.Shares;

namespace Credora.Api.Contracts;

public sealed record ShareProductPolicyVersionResponse(
    Guid Id,
    Guid ShareProductId,
    string ShareClass,
    decimal UnitValue,
    decimal? MinimumSubscriptionUnits,
    decimal? MaximumSubscriptionUnits,
    bool? TransferAllowed,
    bool? RedemptionAllowed,
    int? MinimumHoldingPeriodDays,
    ShareDividendMethod? DividendMethod,
    decimal? DividendRatePercent,
    DateTimeOffset EffectiveFrom,
    DateTimeOffset? EffectiveTo,
    DateTimeOffset CreatedAt,
    Guid? CreatedById);
