using Credora.Domain.Shares;

namespace Credora.Tests;

public sealed class ShareProductPolicyValidationTests
{
    [Fact]
    public void IsValid_AllowsUnconfiguredPolicyWithoutSeedingValues()
    {
        Assert.True(ShareProductPolicyValidation.IsValid(null, null, null, null, null));
    }

    [Fact]
    public void IsValid_RejectsSubscriptionRangeWhenMinimumExceedsMaximum()
    {
        Assert.False(ShareProductPolicyValidation.IsValid(10m, 5m, null, null, null));
    }

    [Fact]
    public void IsValid_RejectsSubscriptionWithMoreThanFourDecimalPlaces()
    {
        Assert.False(ShareProductPolicyValidation.IsValid(1.00001m, null, null, null, null));
    }

    [Fact]
    public void IsValid_RejectsUndefinedDividendMethod()
    {
        Assert.False(ShareProductPolicyValidation.IsValid(
            null, null, null, (ShareDividendMethod)99, null));
    }
}
