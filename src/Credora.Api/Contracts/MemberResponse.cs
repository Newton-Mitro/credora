using Credora.Domain.Memberships;

namespace Credora.Api.Contracts;

public sealed record MemberResponse(
    Guid Id,
    Guid OrganizationId,
    Guid CustomerId,
    string CustomerName,
    string MemberNumber,
    MemberStatus Status,
    DateTimeOffset? ActivatedAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt,
    Guid? CreatedById,
    Guid? UpdatedById);
