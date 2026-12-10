using System.ComponentModel.DataAnnotations;
using Credora.Domain.Customers;

namespace Credora.Api.Contracts;

public sealed record CreateCustomerAddressRequest(
    CustomerAddressType AddressType,
    [param: Required, StringLength(200)] string Line1,
    [param: StringLength(200)] string? Line2,
    [param: Required, StringLength(100)] string City,
    [param: StringLength(100)] string? District,
    [param: StringLength(100)] string? Region,
    [param: StringLength(30)] string? PostalCode,
    [param: Required, StringLength(3, MinimumLength = 2)] string CountryCode);
