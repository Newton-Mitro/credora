using System.ComponentModel.DataAnnotations;
using Credora.Domain.Memberships;

namespace Credora.Api.Contracts;

public sealed record DecideShareSubscriptionRequest(
    [param: Required] ShareSubscriptionDecision? Decision,
    [param: Required, StringLength(1000, MinimumLength = 1)] string Notes);
