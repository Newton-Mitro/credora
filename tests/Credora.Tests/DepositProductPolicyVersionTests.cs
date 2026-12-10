using Credora.Domain.Deposits;

namespace Credora.Tests;

public sealed class DepositProductPolicyVersionTests
{
    [Fact]
    public void FromProduct_CopiesConfiguredPolicyIntoAnOpenVersion()
    {
        var product = new DepositProduct
        {
            OrganizationId = Guid.NewGuid(),
            Type = DepositProductType.FixedDeposit,
            AnnualInterestRatePercent = 8.5m,
            MinimumBalance = 500m,
            MaturityInstruction = DepositMaturityInstruction.RenewPrincipal
        };

        var version = DepositProductPolicyVersion.FromProduct(product, DateTimeOffset.UtcNow);

        Assert.Equal(product.Id, version.DepositProductId);
        Assert.Equal(product.OrganizationId, version.OrganizationId);
        Assert.Equal(product.Type, version.Type);
        Assert.Equal(product.AnnualInterestRatePercent, version.AnnualInterestRatePercent);
        Assert.Equal(product.MinimumBalance, version.MinimumBalance);
        Assert.Equal(product.MaturityInstruction, version.MaturityInstruction);
        Assert.Null(version.EffectiveTo);
    }

    [Fact]
    public void CloseAt_RejectsInvalidOrRepeatedClosure()
    {
        var effectiveFrom = DateTimeOffset.UtcNow;
        var version = DepositProductPolicyVersion.FromProduct(new DepositProduct(), effectiveFrom);
        var effectiveTo = effectiveFrom.AddSeconds(1);

        Assert.Throws<InvalidOperationException>(() => version.CloseAt(effectiveFrom));
        version.CloseAt(effectiveTo);
        Assert.True(version.IsEffectiveAt(effectiveFrom));
        Assert.False(version.IsEffectiveAt(effectiveTo));
        Assert.Throws<InvalidOperationException>(() => version.CloseAt(effectiveFrom.AddSeconds(2)));
    }
}
