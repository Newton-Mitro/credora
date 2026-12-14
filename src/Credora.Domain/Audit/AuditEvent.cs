using Credora.Domain.Common;

namespace Credora.Domain.Audit;

public sealed class AuditEvent : OrganizationScopedEntity
{
    public Guid? ActorUserId { get; set; }
    public string ActorName { get; set; } = string.Empty;
    public string HttpMethod { get; set; } = string.Empty;
    public string RouteTemplate { get; set; } = string.Empty;
    public string ResourceType { get; set; } = string.Empty;
    public string? ResourceId { get; set; }
    public string Action { get; set; } = string.Empty;
    public int StatusCode { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public string? ChangesJson { get; set; }
}
