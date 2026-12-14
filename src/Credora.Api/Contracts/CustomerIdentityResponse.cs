using Credora.Domain.Customers;

namespace Credora.Api.Contracts;

public sealed record CustomerIdentityResponse(
    Guid Id,
    CustomerType CustomerType,
    string? OrganizationName,
    string? FirstName,
    string? LastName,
    DateOnly? DateOfBirth,
    string? NationalId,
    string? PassportNumber,
    string? Email,
    string? Phone,
    string? Address,
    Guid? BranchId = null);
