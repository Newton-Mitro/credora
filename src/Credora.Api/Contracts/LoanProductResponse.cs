using Credora.Domain.Loans;

namespace Credora.Api.Contracts;

public sealed record LoanProductResponse(
    Guid Id,
    string Code,
    string Name,
    LoanProductType Type,
    string CurrencyCode,
    Guid? LoanReceivableAccountId,
    Guid? InterestIncomeAccountId,
    Guid? ProcessingFeeIncomeAccountId,
    Guid? LateFeeIncomeAccountId,
    Guid? WriteOffExpenseAccountId,
    bool IsActive,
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
    DateTimeOffset CreatedAt);
