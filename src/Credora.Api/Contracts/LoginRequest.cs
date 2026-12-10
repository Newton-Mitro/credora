using System.ComponentModel.DataAnnotations;

namespace Credora.Api.Contracts;

public sealed record LoginRequest(
    [param: Required, EmailAddress, StringLength(320)] string Email,
    [param: Required, StringLength(256, MinimumLength = 1)] string Password,
    [param: StringLength(20)] string? AuthenticatorCode = null,
    [param: StringLength(50)] string? RecoveryCode = null,
    [param: StringLength(20)] string? EmailOtpCode = null);
