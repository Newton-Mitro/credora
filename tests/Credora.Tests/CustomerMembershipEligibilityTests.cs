using Credora.Domain.Customers;

namespace Credora.Tests;

public sealed class CustomerMembershipEligibilityTests
{
    [Fact]
    public void IndividualIsEligibleOnTheirEighteenthBirthday()
    {
        var customer = new Customer
        {
            CustomerType = CustomerType.Individual,
            DateOfBirth = new DateOnly(2008, 2, 20)
        };

        Assert.True(customer.IsEligibleForMembership(new DateOnly(2026, 2, 20)));
        Assert.False(customer.IsEligibleForMembership(new DateOnly(2026, 2, 19)));
    }

    [Fact]
    public void OrganizationCustomerCannotApplyForMembership()
    {
        var customer = new Customer
        {
            CustomerType = CustomerType.Organization,
            DateOfBirth = new DateOnly(1990, 1, 1)
        };

        Assert.False(customer.IsEligibleForMembership(new DateOnly(2026, 1, 1)));
    }

    [Fact]
    public void MissingOrFutureDateOfBirthIsIneligible()
    {
        var customer = new Customer { CustomerType = CustomerType.Individual };
        Assert.False(customer.IsEligibleForMembership(new DateOnly(2026, 1, 1)));

        customer.DateOfBirth = new DateOnly(2027, 1, 1);
        Assert.False(customer.IsEligibleForMembership(new DateOnly(2026, 1, 1)));
    }

    [Fact]
    public void LeapDayBirthdateReachesEighteenOnMarchFirstInNonLeapYear()
    {
        var customer = new Customer
        {
            CustomerType = CustomerType.Individual,
            DateOfBirth = new DateOnly(2008, 2, 29)
        };

        Assert.False(customer.IsEligibleForMembership(new DateOnly(2026, 2, 28)));
        Assert.True(customer.IsEligibleForMembership(new DateOnly(2026, 3, 1)));
    }
}
