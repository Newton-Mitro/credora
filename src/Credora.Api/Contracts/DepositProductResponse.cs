using Credora.Domain.Deposits;

namespace Credora.Api.Contracts;

public sealed record DepositProductResponse(
    Guid Id,
    string Code,
    string Name,
    DepositProductType Type,
    string CurrencyCode,
    bool IsActive,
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
    Guid? DepositLiabilityAccountId,
    DateTimeOffset CreatedAt);
