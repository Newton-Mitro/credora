using Credora.Domain.Loans;

namespace Credora.Tests;

public sealed class LoanAmortizationCalculatorTests
{
    [Fact]
    public void FlatCalculationSplitsTotalInterestAndAdjustsFinalInstallment()
    {
        var policy = LoanProductPolicyVersion.FromProduct(new LoanProduct
        {
            OrganizationId = Guid.NewGuid(),
            AnnualRatePercent = 12m,
            InterestCalculationMethod = LoanInterestCalculationMethod.Flat,
            MinimumTermMonths = 12,
            MaximumTermMonths = 12,
            RepaymentFrequency = LoanRepaymentFrequency.Monthly,
            GracePeriodDays = 7,
            ProcessingFeePercent = 2m,
            LateFeePercent = 1m,
            RequiresGuarantor = false,
            RequiresCollateral = false
        }, DateTimeOffset.UtcNow);

        var result = LoanAmortizationCalculator.Calculate(
            1200m,
            12,
            policy,
            new DateOnly(2027, 1, 15));

        Assert.Equal(1200m, result.TotalPrincipal);
        Assert.Equal(144m, result.TotalInterest);
        Assert.Equal(12, result.Installments.Count);
        Assert.Equal(100m, result.Installments[11].PrincipalAmount);
        Assert.Equal(new DateOnly(2028, 1, 15), result.Installments[^1].DueDate);
    }

    [Fact]
    public void ProcessingFeeUsesFourDecimalRounding()
    {
        Assert.Equal(12.3457m,
            LoanAmortizationCalculator.CalculateProcessingFee(1234.567m, 1m));
    }

    [Fact]
    public void ReducingBalanceFinalInstallmentPaysRemainingPrincipal()
    {
        var policy = LoanProductPolicyVersion.FromProduct(new LoanProduct
        {
            OrganizationId = Guid.NewGuid(),
            AnnualRatePercent = 12m,
            InterestCalculationMethod = LoanInterestCalculationMethod.ReducingBalance,
            MinimumTermMonths = 6,
            MaximumTermMonths = 60,
            RepaymentFrequency = LoanRepaymentFrequency.Monthly,
            GracePeriodDays = 7,
            ProcessingFeePercent = 1m,
            LateFeePercent = 1m,
            RequiresGuarantor = false,
            RequiresCollateral = false
        }, DateTimeOffset.UtcNow);

        var result = LoanAmortizationCalculator.Calculate(
            1000m,
            12,
            policy,
            new DateOnly(2027, 1, 31));

        Assert.Equal(12, result.Installments.Count);
        Assert.Equal(0m,
            result.Installments.Sum(x => x.PrincipalAmount) - result.TotalPrincipal);
    }
}
