using System.ComponentModel.DataAnnotations;
using Credora.Domain.Customers;

namespace Credora.Api.Contracts;

public sealed record CreateCustomerRelatedPartyRequest(
    [param: Required] CustomerRelatedPartyType? PartyType,
    [param: Required, StringLength(150, MinimumLength = 2)] string Name,
    [param: Required, StringLength(100, MinimumLength = 2)] string Relationship,
    [param: EmailAddress, StringLength(256)] string? Email,
    [param: StringLength(30)] string? Phone);
