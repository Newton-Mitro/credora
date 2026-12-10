using System.ComponentModel.DataAnnotations;
using Credora.Domain.Memberships;

namespace Credora.Api.Contracts;

public sealed record ReviewMembershipApplicationRequest(
    [param: Required] MembershipEligibilityDecision? Decision,
    [param: StringLength(1000)] string? Notes);
