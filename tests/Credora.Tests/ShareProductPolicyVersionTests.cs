using Credora.Domain.Shares;

namespace Credora.Tests;

public sealed class ShareProductPolicyVersionTests
{
    [Fact]
    public void FromProduct_CopiesUnitValueAndConfiguredPolicy()
    {
        var product = new ShareProduct
        {
            OrganizationId = Guid.NewGuid(),
            ShareClass = "Ordinary",
            UnitValue = 100m,
            MinimumSubscriptionUnits = 5m,
            TransferAllowed = false,
            DividendMethod = ShareDividendMethod.DeclaredRate
        };

        var version = ShareProductPolicyVersion.FromProduct(product, DateTimeOffset.UtcNow);

        Assert.Equal(product.Id, version.ShareProductId);
        Assert.Equal(product.OrganizationId, version.OrganizationId);
        Assert.Equal(product.ShareClass, version.ShareClass);
        Assert.Equal(product.UnitValue, version.UnitValue);
        Assert.Equal(product.MinimumSubscriptionUnits, version.MinimumSubscriptionUnits);
        Assert.Equal(product.TransferAllowed, version.TransferAllowed);
        Assert.Equal(product.DividendMethod, version.DividendMethod);
        Assert.Null(version.EffectiveTo);
    }

    [Fact]
    public void CloseAt_RejectsInvalidOrRepeatedClosure()
    {
        var effectiveFrom = DateTimeOffset.UtcNow;
        var version = ShareProductPolicyVersion.FromProduct(new ShareProduct(), effectiveFrom);
        var effectiveTo = effectiveFrom.AddSeconds(1);

        Assert.Throws<InvalidOperationException>(() => version.CloseAt(effectiveFrom));
        version.CloseAt(effectiveTo);
        Assert.True(version.IsEffectiveAt(effectiveFrom));
        Assert.False(version.IsEffectiveAt(effectiveTo));
        Assert.Throws<InvalidOperationException>(() => version.CloseAt(effectiveFrom.AddSeconds(2)));
    }
}
