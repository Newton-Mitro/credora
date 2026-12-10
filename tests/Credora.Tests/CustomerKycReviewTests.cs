using Credora.Domain.Customers;

namespace Credora.Tests;

public sealed class CustomerKycReviewTests
{
    [Theory]
    [InlineData(CustomerKycDecision.Approved, CustomerStatus.Verified)]
    [InlineData(CustomerKycDecision.Rejected, CustomerStatus.Rejected)]
    [InlineData(CustomerKycDecision.MoreInformationRequired, CustomerStatus.PendingKyc)]
    public void ApplyingReviewUpdatesCustomerStatus(CustomerKycDecision decision, CustomerStatus expectedStatus)
    {
        var customer = new Customer { Status = CustomerStatus.PendingKyc };

        customer.ApplyKycReview(decision);

        Assert.Equal(expectedStatus, customer.Status);
    }

    [Fact]
    public void SuspendedCustomerCannotReceiveKycReview()
    {
        var customer = new Customer { Status = CustomerStatus.Suspended };

        Assert.Throws<InvalidOperationException>(() => customer.ApplyKycReview(CustomerKycDecision.Approved));
        Assert.Equal(CustomerStatus.Suspended, customer.Status);
    }
}
