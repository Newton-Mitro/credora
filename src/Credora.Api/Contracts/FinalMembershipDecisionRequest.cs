using System.ComponentModel.DataAnnotations;
using Credora.Domain.Memberships;

namespace Credora.Api.Contracts;

public sealed record FinalMembershipDecisionRequest(
    [param: Required] MembershipApplicationDecision? Decision,
    [param: StringLength(1000)] string? Notes);
