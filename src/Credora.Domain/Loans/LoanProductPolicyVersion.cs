using Credora.Domain.Common;

namespace Credora.Domain.Loans;

public sealed class LoanProductPolicyVersion : OrganizationScopedEntity
{
    public Guid LoanProductId { get; set; }
    public DateTimeOffset EffectiveFrom { get; private set; }
    public DateTimeOffset? EffectiveTo { get; private set; }
    public decimal? AnnualRatePercent { get; private set; }
    public LoanInterestCalculationMethod? InterestCalculationMethod { get; private set; }
    public int? MinimumTermMonths { get; private set; }
    public int? MaximumTermMonths { get; private set; }
    public LoanRepaymentFrequency? RepaymentFrequency { get; private set; }
    public int? GracePeriodDays { get; private set; }
    public decimal? ProcessingFeePercent { get; private set; }
    public decimal? LateFeePercent { get; private set; }
    public bool? RequiresGuarantor { get; private set; }
    public bool? RequiresCollateral { get; private set; }

    private LoanProductPolicyVersion()
    {
    }

    public static LoanProductPolicyVersion FromProduct(LoanProduct product, DateTimeOffset effectiveFrom)
    {
        return new LoanProductPolicyVersion
        {
            OrganizationId = product.OrganizationId,
            LoanProductId = product.Id,
            EffectiveFrom = effectiveFrom,
            AnnualRatePercent = product.AnnualRatePercent,
            InterestCalculationMethod = product.InterestCalculationMethod,
            MinimumTermMonths = product.MinimumTermMonths,
            MaximumTermMonths = product.MaximumTermMonths,
            RepaymentFrequency = product.RepaymentFrequency,
            GracePeriodDays = product.GracePeriodDays,
            ProcessingFeePercent = product.ProcessingFeePercent,
            LateFeePercent = product.LateFeePercent,
            RequiresGuarantor = product.RequiresGuarantor,
            RequiresCollateral = product.RequiresCollateral
        };
    }

    public bool Matches(LoanProduct product) =>
        AnnualRatePercent == product.AnnualRatePercent &&
        InterestCalculationMethod == product.InterestCalculationMethod &&
        MinimumTermMonths == product.MinimumTermMonths &&
        MaximumTermMonths == product.MaximumTermMonths &&
        RepaymentFrequency == product.RepaymentFrequency &&
        GracePeriodDays == product.GracePeriodDays &&
        ProcessingFeePercent == product.ProcessingFeePercent &&
        LateFeePercent == product.LateFeePercent &&
        RequiresGuarantor == product.RequiresGuarantor &&
        RequiresCollateral == product.RequiresCollateral;

    public void CloseAt(DateTimeOffset effectiveTo)
    {
        if (EffectiveTo.HasValue || effectiveTo <= EffectiveFrom)
        {
            throw new InvalidOperationException("The policy version cannot be closed at that time.");
        }

        EffectiveTo = effectiveTo;
    }

    public bool IsEffectiveAt(DateTimeOffset instant) =>
        EffectiveFrom <= instant && (!EffectiveTo.HasValue || instant < EffectiveTo.Value);
}
