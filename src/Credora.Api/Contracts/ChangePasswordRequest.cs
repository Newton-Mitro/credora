using System.ComponentModel.DataAnnotations;

namespace Credora.Api.Contracts;

public sealed record ChangePasswordRequest(
    [param: Required, StringLength(256, MinimumLength = 1)] string CurrentPassword,
    [param: Required, StringLength(128, MinimumLength = 12)] string NewPassword);
