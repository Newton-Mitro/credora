using Credora.Domain.Common;

namespace Credora.Domain.Deposits;

public sealed class DepositProductPolicyVersion : OrganizationScopedEntity
{
    public Guid DepositProductId { get; set; }
    public DateTimeOffset EffectiveFrom { get; private set; }
    public DateTimeOffset? EffectiveTo { get; private set; }
    public DepositProductType Type { get; private set; }
    public decimal? AnnualInterestRatePercent { get; private set; }
    public DepositInterestCalculationMethod? InterestCalculationMethod { get; private set; }
    public DepositInterestCreditFrequency? InterestCreditFrequency { get; private set; }
    public decimal? MinimumBalance { get; private set; }
    public decimal? MaximumBalance { get; private set; }
    public int? MinimumTermMonths { get; private set; }
    public int? MaximumTermMonths { get; private set; }
    public DepositMaturityInstruction? MaturityInstruction { get; private set; }
    public bool? AllowEarlyWithdrawal { get; private set; }
    public decimal? EarlyWithdrawalPenaltyPercent { get; private set; }

    private DepositProductPolicyVersion()
    {
    }

    public static DepositProductPolicyVersion FromProduct(DepositProduct product, DateTimeOffset effectiveFrom) =>
        new()
        {
            OrganizationId = product.OrganizationId,
            DepositProductId = product.Id,
            EffectiveFrom = effectiveFrom,
            Type = product.Type,
            AnnualInterestRatePercent = product.AnnualInterestRatePercent,
            InterestCalculationMethod = product.InterestCalculationMethod,
            InterestCreditFrequency = product.InterestCreditFrequency,
            MinimumBalance = product.MinimumBalance,
            MaximumBalance = product.MaximumBalance,
            MinimumTermMonths = product.MinimumTermMonths,
            MaximumTermMonths = product.MaximumTermMonths,
            MaturityInstruction = product.MaturityInstruction,
            AllowEarlyWithdrawal = product.AllowEarlyWithdrawal,
            EarlyWithdrawalPenaltyPercent = product.EarlyWithdrawalPenaltyPercent
        };

    public bool Matches(DepositProduct product) =>
        Type == product.Type &&
        AnnualInterestRatePercent == product.AnnualInterestRatePercent &&
        InterestCalculationMethod == product.InterestCalculationMethod &&
        InterestCreditFrequency == product.InterestCreditFrequency &&
        MinimumBalance == product.MinimumBalance &&
        MaximumBalance == product.MaximumBalance &&
        MinimumTermMonths == product.MinimumTermMonths &&
        MaximumTermMonths == product.MaximumTermMonths &&
        MaturityInstruction == product.MaturityInstruction &&
        AllowEarlyWithdrawal == product.AllowEarlyWithdrawal &&
        EarlyWithdrawalPenaltyPercent == product.EarlyWithdrawalPenaltyPercent;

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
