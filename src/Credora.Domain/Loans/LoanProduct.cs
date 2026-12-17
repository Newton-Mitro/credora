using Credora.Domain.Accounting;
using Credora.Domain.Common;

namespace Credora.Domain.Loans;

public sealed class LoanProduct : OrganizationScopedEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public LoanProductType Type { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public Guid? LoanReceivableAccountId { get; set; }
    public Guid? InterestIncomeAccountId { get; set; }
    public Guid? ProcessingFeeIncomeAccountId { get; set; }
    public Guid? LateFeeIncomeAccountId { get; set; }
    public Guid? WriteOffExpenseAccountId { get; set; }
    public bool IsActive { get; set; } = true;
    public decimal? AnnualRatePercent { get; set; }
    public LoanInterestCalculationMethod? InterestCalculationMethod { get; set; }
    public int? MinimumTermMonths { get; set; }
    public int? MaximumTermMonths { get; set; }
    public LoanRepaymentFrequency? RepaymentFrequency { get; set; }
    public int? GracePeriodDays { get; set; }
    public decimal? ProcessingFeePercent { get; set; }
    public decimal? LateFeePercent { get; set; }
    public bool? RequiresGuarantor { get; set; }
    public bool? RequiresCollateral { get; set; }
    public ChartOfAccount? LoanReceivableAccount { get; set; }
}

public enum LoanProductType
{
    GeneralLoan,
    PersonalLoan,
    SmeLoan,
    EducationLoan,
    EmergencyLoan,
    BusinessLoan
}

public enum LoanInterestCalculationMethod
{
    Flat,
    ReducingBalance
}

public enum LoanRepaymentFrequency
{
    Weekly,
    Fortnightly,
    Monthly
}

public enum LoanRepaymentChannel
{
    TellerCash,
    BankTransfer
}
