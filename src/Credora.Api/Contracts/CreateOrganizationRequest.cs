namespace Credora.Api.Contracts;

public sealed record CreateOrganizationRequest(
    string Code,
    string Name,
    string? RegistrationNumber,
    string? Address,
    string? Phone,
    string? Email,
    string CurrencyCode);
