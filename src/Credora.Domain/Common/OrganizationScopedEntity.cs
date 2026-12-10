namespace Credora.Domain.Common;

public abstract class OrganizationScopedEntity : AuditableEntity
{
    public Guid OrganizationId { get; set; }
}
