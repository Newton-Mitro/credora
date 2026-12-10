using Credora.Domain.Common;

namespace Credora.Domain.Customers;

public sealed class CustomerRelatedParty : OrganizationScopedEntity
{
    public Guid CustomerId { get; set; }
    public CustomerRelatedPartyType PartyType { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Relationship { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
}

public enum CustomerRelatedPartyType
{
    FamilyMember,
    Nominee,
    Introducer
}
