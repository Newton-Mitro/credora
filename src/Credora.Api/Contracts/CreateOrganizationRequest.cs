using System.ComponentModel.DataAnnotations;

namespace Credora.Api.Contracts;

public sealed record CreateOrganizationRequest(
    string Code,
    string Name,
    string? RegistrationNumber,
    string? Address,
    string? Phone,
    string? Email,
    string CurrencyCode,
    [param: Range(1, 100000)] int StaffSeatLimit = 10);
