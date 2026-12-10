namespace Credora.Domain.Loans;

public static class LoanProductPolicyValidation
{
    public static bool IsValid(
        decimal? annualRatePercent,
        LoanInterestCalculationMethod? calculationMethod,
        int? minimumTermMonths,
        int? maximumTermMonths,
        LoanRepaymentFrequency? repaymentFrequency,
        int? gracePeriodDays,
        decimal? processingFeePercent,
        decimal? lateFeePercent)
    {
        return IsValidPercent(annualRatePercent) &&
            (calculationMethod is null || Enum.IsDefined(calculationMethod.Value)) &&
            (minimumTermMonths is null || minimumTermMonths > 0) &&
            (maximumTermMonths is null || maximumTermMonths > 0) &&
            (minimumTermMonths is null || maximumTermMonths is null || minimumTermMonths <= maximumTermMonths) &&
            (repaymentFrequency is null || Enum.IsDefined(repaymentFrequency.Value)) &&
            (gracePeriodDays is null || gracePeriodDays >= 0) &&
            IsValidPercent(processingFeePercent) &&
            IsValidPercent(lateFeePercent);
    }

    private static bool IsValidPercent(decimal? value) =>
        value is null || value is >= 0m and <= 100m;
}
