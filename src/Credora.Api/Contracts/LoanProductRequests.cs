using System.ComponentModel.DataAnnotations;
using Credora.Domain.Loans;

namespace Credora.Api.Contracts;

public sealed record CreateLoanProductRequest(
    [param: Required, StringLength(30, MinimumLength = 2)] string Code,
    [param: Required, StringLength(120, MinimumLength = 2)] string Name,
    [param: EnumDataType(typeof(LoanProductType))] LoanProductType Type,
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
    DateTimeOffset? PolicyEffectiveFrom,
    Guid? LoanReceivableAccountId = null,
    Guid? InterestIncomeAccountId = null,
    Guid? ProcessingFeeIncomeAccountId = null,
    Guid? LateFeeIncomeAccountId = null,
    Guid? WriteOffExpenseAccountId = null);

public sealed record UpdateLoanProductRequest(
    [param: Required, StringLength(120, MinimumLength = 2)] string Name,
    [param: EnumDataType(typeof(LoanProductType))] LoanProductType Type,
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
    DateTimeOffset? PolicyEffectiveFrom,
    Guid? LoanReceivableAccountId = null,
    Guid? InterestIncomeAccountId = null,
    Guid? ProcessingFeeIncomeAccountId = null,
    Guid? LateFeeIncomeAccountId = null,
    Guid? WriteOffExpenseAccountId = null);

public sealed record SetLoanProductActiveRequest(bool IsActive);
