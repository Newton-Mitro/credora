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

        customer.ApplyKycReview(decision, Guid.NewGuid());

        Assert.Equal(expectedStatus, customer.Status);
    }

    [Fact]
    public void SuspendedCustomerCannotReceiveKycReview()
    {
        var customer = new Customer { Status = CustomerStatus.Suspended };

        Assert.Throws<InvalidOperationException>(() =>
            customer.ApplyKycReview(CustomerKycDecision.Approved, Guid.NewGuid()));
        Assert.Equal(CustomerStatus.Suspended, customer.Status);
    }

    [Fact]
    public void CustomerCreatorCannotReviewTheirOwnKyc()
    {
        var creator = Guid.NewGuid();
        var customer = new Customer
        {
            CreatedById = creator,
            Status = CustomerStatus.PendingKyc
        };

        var exception = Assert.Throws<InvalidOperationException>(() =>
            customer.ApplyKycReview(CustomerKycDecision.Approved, creator));

        Assert.Equal("The staff member who created the customer cannot review their KYC.", exception.Message);
        Assert.Equal(CustomerStatus.PendingKyc, customer.Status);
    }
}
