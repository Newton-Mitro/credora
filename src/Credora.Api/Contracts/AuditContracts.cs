using Credora.Domain.Audit;

namespace Credora.Api.Contracts;

public sealed record AuditEventResponse(
    Guid Id,
    Guid? ActorUserId,
    string ActorName,
    string HttpMethod,
    string RouteTemplate,
    string ResourceType,
    string? ResourceId,
    string Action,
    int StatusCode,
    string? IpAddress,
    string? UserAgent,
    IReadOnlyList<AuditChange> Changes,
    DateTimeOffset OccurredAt);
