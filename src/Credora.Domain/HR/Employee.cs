using Credora.Domain.Common;

namespace Credora.Domain.HR;

public enum EmployeeStatus
{
    Active,
    OnLeave,
    Separated
}

public sealed class Employee : OrganizationScopedEntity
{
    public Guid? BranchId { get; set; }
    public string EmployeeNumber { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public Guid? UserId { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public DateOnly? JoinedOn { get; set; }
    public DateOnly? SeparatedOn { get; set; }
    public EmployeeStatus Status { get; set; } = EmployeeStatus.Active;
}
