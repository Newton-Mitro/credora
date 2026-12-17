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

    public IReadOnlyList<string> MissingSanctionSettings()
    {
        var missing = new List<string>();
        if (!AnnualRatePercent.HasValue) missing.Add("annual rate");
        if (!InterestCalculationMethod.HasValue) missing.Add("interest calculation method");
        if (!MinimumTermMonths.HasValue) missing.Add("minimum term");
        if (!MaximumTermMonths.HasValue) missing.Add("maximum term");
        if (!RepaymentFrequency.HasValue) missing.Add("repayment frequency");
        if (!GracePeriodDays.HasValue) missing.Add("grace period");
        if (!ProcessingFeePercent.HasValue) missing.Add("processing fee");
        if (!LateFeePercent.HasValue) missing.Add("late fee");
        if (!RequiresGuarantor.HasValue) missing.Add("guarantor requirement");
        if (!RequiresCollateral.HasValue) missing.Add("collateral requirement");
        return missing;
    }

    public void ValidateSanctionTerm(int termMonths)
    {
        if (termMonths <= 0)
        {
            throw new InvalidOperationException("The approved term must be a positive number of months.");
        }
        var missing = MissingSanctionSettings();
        if (missing.Count > 0)
        {
            throw new InvalidOperationException(
                $"Complete the effective loan product policy before sanctioning: {string.Join(", ", missing)}.");
        }
        if (!LoanProductPolicyValidation.IsValid(
                AnnualRatePercent,
                InterestCalculationMethod,
                MinimumTermMonths,
                MaximumTermMonths,
                RepaymentFrequency,
                GracePeriodDays,
                ProcessingFeePercent,
                LateFeePercent))
        {
            throw new InvalidOperationException("The effective loan product policy contains invalid values.");
        }
        var minimumTermMonths = MinimumTermMonths.GetValueOrDefault();
        var maximumTermMonths = MaximumTermMonths.GetValueOrDefault();
        if (termMonths < minimumTermMonths || termMonths > maximumTermMonths)
        {
            throw new InvalidOperationException(
                $"The approved term must be between {minimumTermMonths} and {maximumTermMonths} months.");
        }
    }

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
