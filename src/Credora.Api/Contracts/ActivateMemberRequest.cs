namespace Credora.Api.Contracts;

public sealed record ActivateMemberRequest(Guid CustomerId, string MemberNumber);
