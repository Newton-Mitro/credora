using System.ComponentModel.DataAnnotations;

namespace Credora.Api.Contracts;

public sealed record MfaStatusResponse(bool IsEnabled, bool EmailOtpEnabled, bool CanEnableEmailOtp);

public sealed record MfaSetupRequest(
    [param: Required, StringLength(256, MinimumLength = 1)] string Password);

public sealed record MfaSetupResponse(
    string SharedKey,
    string OtpAuthUri,
    string AccountName,
    string Issuer);

public sealed record VerifyAuthenticatorRequest(
    [param: Required, StringLength(20)] string Code);

public sealed record EnableMfaResponse(IReadOnlyList<string> RecoveryCodes);

public sealed record DisableMfaRequest(
    [param: Required, StringLength(256, MinimumLength = 1)] string Password,
    [param: StringLength(20)] string? AuthenticatorCode = null,
    [param: StringLength(50)] string? RecoveryCode = null);

public sealed record RegenerateRecoveryCodesRequest(
    [param: Required, StringLength(256, MinimumLength = 1)] string Password,
    [param: StringLength(20)] string? AuthenticatorCode = null,
    [param: StringLength(50)] string? RecoveryCode = null);

public sealed record SetEmailOtpRequest(
    bool Enabled,
    [param: Required, StringLength(256, MinimumLength = 1)] string Password,
    [param: StringLength(20)] string? AuthenticatorCode = null,
    [param: StringLength(50)] string? RecoveryCode = null);

public sealed record RequestEmailOtpRequest(
    [param: Required, EmailAddress, StringLength(320)] string Email,
    [param: Required, StringLength(256, MinimumLength = 1)] string Password);

public sealed record EmailOtpSendResponse(int ExpiresInSeconds, int ResendAfterSeconds);
