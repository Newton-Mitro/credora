using Credora.Domain.Deposits;

namespace Credora.Api.Contracts;

public sealed record DepositProductPolicyVersionResponse(
    Guid Id,
    Guid DepositProductId,
    DepositProductType Type,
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
    DateTimeOffset EffectiveFrom,
    DateTimeOffset? EffectiveTo,
    DateTimeOffset CreatedAt,
    Guid? CreatedById);
