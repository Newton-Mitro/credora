using Credora.Domain.Loans;

namespace Credora.Api.Contracts;

public sealed record LoanProductPolicyVersionResponse(
    Guid Id,
    Guid LoanProductId,
    decimal? AnnualRatePercent,
    LoanInterestCalculationMethod? InterestCalculationMethod,
    int? MinimumTermMonths,
    int? MaximumTermMonths,
    LoanRepaymentFrequency? RepaymentFrequency,
    int? GracePeriodDays,
    decimal? ProcessingFeePercent,
    decimal? LateFeePercent,
    bool? RequiresGuarantor,
    bool? RequiresCollateral,
    DateTimeOffset EffectiveFrom,
    DateTimeOffset? EffectiveTo,
    DateTimeOffset CreatedAt,
    Guid? CreatedById);
