namespace Credora.Application.Abstractions;

public interface IOrganizationContext
{
    Guid? OrganizationId { get; }
    bool HasOrganization { get; }
    Guid? AssignedBranchId => null;
}
