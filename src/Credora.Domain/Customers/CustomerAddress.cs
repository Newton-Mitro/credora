using Credora.Domain.Common;

namespace Credora.Domain.Customers;

public sealed class CustomerAddress : OrganizationScopedEntity
{
    public Guid CustomerId { get; set; }
    public CustomerAddressType AddressType { get; set; }
    public string Line1 { get; set; } = string.Empty;
    public string? Line2 { get; set; }
    public string City { get; set; } = string.Empty;
    public string? District { get; set; }
    public string? Region { get; set; }
    public string? PostalCode { get; set; }
    public string CountryCode { get; set; } = string.Empty;
}

public enum CustomerAddressType
{
    Present,
    Permanent,
    RegisteredOffice,
    Other
}
