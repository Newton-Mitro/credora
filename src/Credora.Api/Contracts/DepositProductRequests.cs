using System.ComponentModel.DataAnnotations;
using Credora.Domain.Deposits;

namespace Credora.Api.Contracts;

public sealed record CreateDepositProductRequest(
    [param: Required, StringLength(30, MinimumLength = 2)] string Code,
    [param: Required, StringLength(120, MinimumLength = 2)] string Name,
    [param: EnumDataType(typeof(DepositProductType))] DepositProductType Type,
    decimal? AnnualInterestRatePercent,
    DepositInterestCalculationMethod? InterestCalculationMethod,
    DepositInterestCreditFrequency? InterestCreditFrequency,
    decimal? MinimumBalance,
    decimal? MaximumBalance,
    int? MinimumTermMonths,
    int? MaximumTermMonths,
    DepositMaturityInstruction? MaturityInstruction,
    bool? AllowEarlyWithdrawal,
    decimal? EarlyWithdrawalPenaltyPercent,
    DateTimeOffset? PolicyEffectiveFrom,
    Guid? DepositLiabilityAccountId = null);

public sealed record UpdateDepositProductRequest(
    [param: Required, StringLength(120, MinimumLength = 2)] string Name,
    [param: EnumDataType(typeof(DepositProductType))] DepositProductType Type,
    decimal? AnnualInterestRatePercent,
    DepositInterestCalculationMethod? InterestCalculationMethod,
    DepositInterestCreditFrequency? InterestCreditFrequency,
    decimal? MinimumBalance,
    decimal? MaximumBalance,
    int? MinimumTermMonths,
    int? MaximumTermMonths,
    DepositMaturityInstruction? MaturityInstruction,
    bool? AllowEarlyWithdrawal,
    decimal? EarlyWithdrawalPenaltyPercent,
    DateTimeOffset? PolicyEffectiveFrom,
    Guid? DepositLiabilityAccountId = null);

public sealed record SetDepositProductActiveRequest(bool IsActive);
