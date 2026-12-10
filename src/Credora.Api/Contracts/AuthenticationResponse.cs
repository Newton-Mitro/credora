namespace Credora.Api.Contracts;

public sealed record AuthenticationResponse(
    string AccessToken,
    string TokenType,
    DateTimeOffset ExpiresAt);

public sealed record LoginChallengeResponse(bool RequiresTwoFactor, bool EmailOtpAvailable);

public sealed record CurrentUserResponse(
    Guid Id,
    string Email,
    string DisplayName,
    bool IsPlatformAdministrator,
    IReadOnlyList<OrganizationAccessSummary> Organizations);

public sealed record OrganizationAccessSummary(
    Guid Id,
    string Code,
    string Name,
    string RoleCode,
    IReadOnlyList<string> Permissions);
