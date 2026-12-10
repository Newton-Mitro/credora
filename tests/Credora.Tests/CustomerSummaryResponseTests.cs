using System.Text.Json;
using Credora.Api.Contracts;
using Credora.Domain.Customers;

namespace Credora.Tests;

public sealed class CustomerSummaryResponseTests
{
    [Fact]
    public void SummaryResponseDoesNotSerializeSensitiveIdentityFields()
    {
        var response = new CustomerSummaryResponse(
            Guid.NewGuid(),
            CustomerType.Individual,
            null,
            "Alex",
            "Morgan",
            "alex@example.test",
            null,
            CustomerStatus.PendingKyc,
            DateTimeOffset.UtcNow);

        var json = JsonSerializer.Serialize(response);

        Assert.DoesNotContain("DateOfBirth", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("NationalId", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("PassportNumber", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Address", json, StringComparison.OrdinalIgnoreCase);
    }
}
