using System.ComponentModel.DataAnnotations;

namespace Credora.Api.Contracts;

public sealed record CreateShareSubscriptionRequest(
    [param: Required] Guid ShareProductId,
    [param: Range(typeof(decimal), "0.0001", "99999999999999.9999")] decimal Units);
