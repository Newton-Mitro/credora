namespace Credora.Domain.Deposits;

public static class DepositProductPolicyValidation
{
    public static bool IsValid(
        decimal? annualInterestRatePercent,
        DepositInterestCalculationMethod? interestCalculationMethod,
        DepositInterestCreditFrequency? interestCreditFrequency,
        decimal? minimumBalance,
        decimal? maximumBalance,
        int? minimumTermMonths,
        int? maximumTermMonths,
        DepositMaturityInstruction? maturityInstruction,
        decimal? earlyWithdrawalPenaltyPercent)
    {
        return IsValidPercent(annualInterestRatePercent) &&
            (interestCalculationMethod is null || Enum.IsDefined(interestCalculationMethod.Value)) &&
            (interestCreditFrequency is null || Enum.IsDefined(interestCreditFrequency.Value)) &&
            (minimumBalance is null || minimumBalance >= 0m) &&
            (maximumBalance is null || maximumBalance >= 0m) &&
            (minimumBalance is null || maximumBalance is null || minimumBalance <= maximumBalance) &&
            (minimumTermMonths is null || minimumTermMonths > 0) &&
            (maximumTermMonths is null || maximumTermMonths > 0) &&
            (minimumTermMonths is null || maximumTermMonths is null || minimumTermMonths <= maximumTermMonths) &&
            (maturityInstruction is null || Enum.IsDefined(maturityInstruction.Value)) &&
            IsValidPercent(earlyWithdrawalPenaltyPercent);
    }

    private static bool IsValidPercent(decimal? value) =>
        value is null || value is >= 0m and <= 100m;
}
