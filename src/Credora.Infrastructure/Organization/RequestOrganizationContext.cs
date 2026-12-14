using Credora.Application.Abstractions;

namespace Credora.Infrastructure.Organization;

public sealed class RequestOrganizationContext : IOrganizationContext, ICurrentActorContext
{
    public Guid? OrganizationId { get; private set; }
    public bool HasOrganization => OrganizationId.HasValue;
    public Guid? UserId { get; private set; }
    public Guid? AssignedBranchId { get; private set; }

    public void SetOrganization(Guid organizationId)
    {
        OrganizationId = organizationId;
    }

    public void SetActor(Guid userId)
    {
        UserId = userId;
    }

    public void SetAssignedBranch(Guid? branchId)
    {
        AssignedBranchId = branchId;
    }
}
