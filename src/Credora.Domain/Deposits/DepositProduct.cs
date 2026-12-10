using Credora.Domain.Common;

namespace Credora.Domain.Deposits;

public sealed class DepositProduct : OrganizationScopedEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public DepositProductType Type { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public Guid? DepositLiabilityAccountId { get; set; }
    public bool IsActive { get; set; } = true;
    public decimal? AnnualInterestRatePercent { get; set; }
    public DepositInterestCalculationMethod? InterestCalculationMethod { get; set; }
    public DepositInterestCreditFrequency? InterestCreditFrequency { get; set; }
    public decimal? MinimumBalance { get; set; }
    public decimal? MaximumBalance { get; set; }
    public int? MinimumTermMonths { get; set; }
    public int? MaximumTermMonths { get; set; }
    public DepositMaturityInstruction? MaturityInstruction { get; set; }
    public bool? AllowEarlyWithdrawal { get; set; }
    public decimal? EarlyWithdrawalPenaltyPercent { get; set; }
}

public enum DepositProductType
{
    Savings,
    SpecialDeposit,
    FixedDeposit,
    RecurringDeposit,
    MonthlySavings,
    DoubleDeposit
}

public enum DepositInterestCalculationMethod
{
    Simple,
    Compound
}

public enum DepositInterestCreditFrequency
{
    Monthly,
    Quarterly,
    Annually,
    AtMaturity
}

public enum DepositMaturityInstruction
{
    Payout,
    RenewPrincipal,
    RenewPrincipalAndInterest
}
