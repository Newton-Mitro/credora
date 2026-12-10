using Credora.Domain.Loans;

namespace Credora.Tests;

public sealed class LoanProductPolicyValidationTests
{
    [Fact]
    public void IsValid_AllowsUnconfiguredPolicyWithoutSeedingValues()
    {
        Assert.True(LoanProductPolicyValidation.IsValid(null, null, null, null, null, null, null, null));
    }

    [Theory]
    [InlineData(101)]
    [InlineData(-0.01)]
    public void IsValid_RejectsPercentagesOutsideRange(decimal rate)
    {
        Assert.False(LoanProductPolicyValidation.IsValid(rate, null, null, null, null, null, null, null));
    }

    [Fact]
    public void IsValid_RejectsTermRangeWhenMinimumExceedsMaximum()
    {
        Assert.False(LoanProductPolicyValidation.IsValid(
            null, null, 24, 12, null, null, null, null));
    }
}
