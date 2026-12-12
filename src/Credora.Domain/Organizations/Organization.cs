using Credora.Domain.Common;

namespace Credora.Domain.Organizations;

public sealed class Organization : AuditableEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? RegistrationNumber { get; set; }
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string CurrencyCode { get; set; } = "USD";
    public int StaffSeatLimit { get; set; } = 10;
    public OrganizationStatus Status { get; set; } = OrganizationStatus.PendingVerification;
}

public enum OrganizationStatus
{
    PendingVerification,
    Active,
    Suspended,
    Deactivated
}
