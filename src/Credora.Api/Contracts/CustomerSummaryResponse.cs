using Credora.Domain.Customers;

namespace Credora.Api.Contracts;

public sealed record CustomerSummaryResponse(
    Guid Id,
    CustomerType CustomerType,
    string? OrganizationName,
    string? FirstName,
    string? LastName,
    string? Email,
    string? Phone,
    CustomerStatus Status,
    DateTimeOffset CreatedAt,
    Guid? BranchId = null);
