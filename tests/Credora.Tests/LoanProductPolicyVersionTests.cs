using Credora.Domain.Loans;

namespace Credora.Tests;

public sealed class LoanProductPolicyVersionTests
{
    [Fact]
    public void FromProduct_CopiesConfiguredPolicyAndStartsOpenVersion()
    {
        var product = new LoanProduct
        {
            OrganizationId = Guid.NewGuid(),
            AnnualRatePercent = 12.5m,
            MinimumTermMonths = 3,
            RequiresGuarantor = true
        };
        var effectiveFrom = DateTimeOffset.UtcNow;

        var version = LoanProductPolicyVersion.FromProduct(product, effectiveFrom);

        Assert.Equal(product.Id, version.LoanProductId);
        Assert.Equal(product.OrganizationId, version.OrganizationId);
        Assert.Equal(product.AnnualRatePercent, version.AnnualRatePercent);
        Assert.Equal(product.MinimumTermMonths, version.MinimumTermMonths);
        Assert.True(version.IsEffectiveAt(effectiveFrom));
        Assert.Null(version.EffectiveTo);
    }

    [Fact]
    public void CloseAt_EndsVersionExclusively()
    {
        var effectiveFrom = DateTimeOffset.UtcNow;
        var version = LoanProductPolicyVersion.FromProduct(new LoanProduct(), effectiveFrom);
        var effectiveTo = effectiveFrom.AddMinutes(1);

        version.CloseAt(effectiveTo);

        Assert.True(version.IsEffectiveAt(effectiveFrom));
        Assert.False(version.IsEffectiveAt(effectiveTo));
        Assert.Equal(effectiveTo, version.EffectiveTo);
    }

    [Fact]
    public void CloseAt_RejectsAnInvalidOrRepeatedClose()
    {
        var effectiveFrom = DateTimeOffset.UtcNow;
        var version = LoanProductPolicyVersion.FromProduct(new LoanProduct(), effectiveFrom);

        Assert.Throws<InvalidOperationException>(() => version.CloseAt(effectiveFrom));
        version.CloseAt(effectiveFrom.AddSeconds(1));
        Assert.Throws<InvalidOperationException>(() => version.CloseAt(effectiveFrom.AddSeconds(2)));
    }
}
