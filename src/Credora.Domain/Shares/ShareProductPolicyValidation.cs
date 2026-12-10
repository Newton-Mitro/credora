namespace Credora.Domain.Shares;

public static class ShareProductPolicyValidation
{
    public static bool IsValid(
        decimal? minimumSubscriptionUnits,
        decimal? maximumSubscriptionUnits,
        int? minimumHoldingPeriodDays,
        ShareDividendMethod? dividendMethod,
        decimal? dividendRatePercent)
    {
        return IsValidUnits(minimumSubscriptionUnits) &&
            IsValidUnits(maximumSubscriptionUnits) &&
            (minimumSubscriptionUnits is null || maximumSubscriptionUnits is null ||
                minimumSubscriptionUnits <= maximumSubscriptionUnits) &&
            (minimumHoldingPeriodDays is null || minimumHoldingPeriodDays >= 0) &&
            (dividendMethod is null || Enum.IsDefined(dividendMethod.Value)) &&
            IsValidPercent(dividendRatePercent);
    }

    private static bool IsValidUnits(decimal? value) =>
        value is null || value is > 0m and <= 99_999_999_999_999.9999m &&
        decimal.Round(value.Value, 4) == value.Value;

    private static bool IsValidPercent(decimal? value) =>
        value is null || value is >= 0m and <= 100m;
}
