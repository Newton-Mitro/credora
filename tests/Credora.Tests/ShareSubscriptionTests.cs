using Credora.Domain.Memberships;
using Credora.Domain.Shares;

namespace Credora.Tests;

public sealed class ShareSubscriptionTests
{
    [Fact]
    public void Request_CapturesTheEffectiveProductPolicyAndCalculatedValue()
    {
        var organizationId = Guid.NewGuid();
        var product = Product(organizationId, minimum: 2m, maximum: 10m);
        var policy = ShareProductPolicyVersion.FromProduct(product, DateTimeOffset.UtcNow.AddMinutes(-1));

        var subscription = ShareSubscription.Request(
            organizationId,
            Guid.NewGuid(),
            product,
            policy,
            3.5m,
            Guid.NewGuid(),
            DateTimeOffset.UtcNow);

        Assert.Equal(ShareSubscriptionStatus.PendingApproval, subscription.Status);
        Assert.Equal(3.5m, subscription.Units);
        Assert.Equal(125m, subscription.UnitValue);
        Assert.Equal(437.5m, subscription.TotalValue);
        Assert.Equal("BDT", subscription.CurrencyCode);
        Assert.Equal(policy.Id, subscription.ShareProductPolicyVersionId);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("1")]
    [InlineData("10.00001")]
    public void Request_RejectsUnitsOutsidePolicyOrPrecision(string input)
    {
        var organizationId = Guid.NewGuid();
        var product = Product(organizationId, minimum: 2m, maximum: 10m);
        var policy = ShareProductPolicyVersion.FromProduct(product, DateTimeOffset.UtcNow.AddMinutes(-1));
        var units = decimal.Parse(input, System.Globalization.CultureInfo.InvariantCulture);

        Assert.Throws<InvalidOperationException>(() =>
            ShareSubscription.Request(
                organizationId,
                Guid.NewGuid(),
                product,
                policy,
                units,
                Guid.NewGuid(),
                DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Request_EnforcesMaximumAcrossExistingNonRejectedSubscriptions()
    {
        var organizationId = Guid.NewGuid();
        var product = Product(organizationId, minimum: null, maximum: 10m);
        var policy = ShareProductPolicyVersion.FromProduct(product, DateTimeOffset.UtcNow.AddMinutes(-1));

        Assert.Throws<InvalidOperationException>(() =>
            ShareSubscription.Request(
                organizationId,
                Guid.NewGuid(),
                product,
                policy,
                3m,
                Guid.NewGuid(),
                DateTimeOffset.UtcNow,
                existingProductUnits: 8m));
    }

    [Fact]
    public void Decide_RequiresDifferentApproverAndRecordsDecision()
    {
        var organizationId = Guid.NewGuid();
        var requesterId = Guid.NewGuid();
        var product = Product(organizationId, minimum: null, maximum: null);
        var policy = ShareProductPolicyVersion.FromProduct(product, DateTimeOffset.UtcNow.AddMinutes(-1));
        var subscription = ShareSubscription.Request(
            organizationId,
            Guid.NewGuid(),
            product,
            policy,
            1m,
            requesterId,
            DateTimeOffset.UtcNow);

        Assert.Throws<InvalidOperationException>(() =>
            subscription.Decide(
                ShareSubscriptionDecision.Approved,
                requesterId,
                DateTimeOffset.UtcNow,
                "Reviewed."));

        var approverId = Guid.NewGuid();
        var record = subscription.Decide(
            ShareSubscriptionDecision.Approved,
            approverId,
            DateTimeOffset.UtcNow,
            "Subscription commitment reviewed.");

        Assert.Equal(ShareSubscriptionStatus.Approved, subscription.Status);
        Assert.Equal(approverId, record.DecidedByUserId);
        Assert.Equal(ShareSubscriptionDecision.Approved, record.Decision);
        Assert.Throws<InvalidOperationException>(() =>
            subscription.Decide(
                ShareSubscriptionDecision.Rejected,
                Guid.NewGuid(),
                DateTimeOffset.UtcNow,
                "Cannot decide twice."));
    }

    private static ShareProduct Product(Guid organizationId, decimal? minimum, decimal? maximum) =>
        new()
        {
            OrganizationId = organizationId,
            Code = "COMMON",
            Name = "Common shares",
            ShareClass = "Common",
            UnitValue = 125m,
            CurrencyCode = "BDT",
            MinimumSubscriptionUnits = minimum,
            MaximumSubscriptionUnits = maximum
        };
}
