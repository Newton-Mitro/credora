using Credora.Domain.Deposits;

namespace Credora.Tests;

public sealed class DepositProductPolicyValidationTests
{
    [Fact]
    public void IsValid_AllowsUnconfiguredPolicyWithoutSeedingValues()
    {
        Assert.True(DepositProductPolicyValidation.IsValid(
            null, null, null, null, null, null, null, null, null));
    }

    [Theory]
    [InlineData(101)]
    [InlineData(-0.01)]
    public void IsValid_RejectsPercentagesOutsideRange(decimal rate)
    {
        Assert.False(DepositProductPolicyValidation.IsValid(
            rate, null, null, null, null, null, null, null, null));
    }

    [Fact]
    public void IsValid_RejectsBalanceRangeWhenMinimumExceedsMaximum()
    {
        Assert.False(DepositProductPolicyValidation.IsValid(
            null, null, null, 100m, 50m, null, null, null, null));
    }

    [Fact]
    public void IsValid_RejectsTermRangeWhenMinimumExceedsMaximum()
    {
        Assert.False(DepositProductPolicyValidation.IsValid(
            null, null, null, null, null, 24, 12, null, null));
    }

    [Fact]
    public void IsValid_RejectsUndefinedMaturityInstruction()
    {
        Assert.False(DepositProductPolicyValidation.IsValid(
            null, null, null, null, null, null, null, (DepositMaturityInstruction)99, null));
    }
}
