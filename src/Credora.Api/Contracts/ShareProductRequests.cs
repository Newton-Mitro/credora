using System.ComponentModel.DataAnnotations;
using Credora.Domain.Shares;

namespace Credora.Api.Contracts;

public sealed record CreateShareProductRequest(
    [param: Required, StringLength(30, MinimumLength = 2)] string Code,
    [param: Required, StringLength(120, MinimumLength = 2)] string Name,
    [param: Required, StringLength(50, MinimumLength = 2)] string ShareClass,
    decimal UnitValue,
    decimal? MinimumSubscriptionUnits,
    decimal? MaximumSubscriptionUnits,
    bool? TransferAllowed,
    bool? RedemptionAllowed,
    int? MinimumHoldingPeriodDays,
    ShareDividendMethod? DividendMethod,
    decimal? DividendRatePercent,
    DateTimeOffset? PolicyEffectiveFrom);

public sealed record UpdateShareProductRequest(
    [param: Required, StringLength(120, MinimumLength = 2)] string Name,
    [param: Required, StringLength(50, MinimumLength = 2)] string ShareClass,
    decimal UnitValue,
    decimal? MinimumSubscriptionUnits,
    decimal? MaximumSubscriptionUnits,
    bool? TransferAllowed,
    bool? RedemptionAllowed,
    int? MinimumHoldingPeriodDays,
    ShareDividendMethod? DividendMethod,
    decimal? DividendRatePercent,
    DateTimeOffset? PolicyEffectiveFrom);

public sealed record SetShareProductActiveRequest(bool IsActive);
