using Credora.Domain.Customers;

namespace Credora.Api.Contracts;

public sealed record CustomerRelatedPartyResponse(
    Guid Id,
    Guid CustomerId,
    CustomerRelatedPartyType PartyType,
    string Name,
    string Relationship,
    string? Email,
    string? Phone,
    DateTimeOffset CreatedAt);
