namespace Credora.Api.Contracts;

public sealed record MemberCertificateResponse(
    string OrganizationName,
    string OrganizationCode,
    string? OrganizationRegistrationNumber,
    string? OrganizationAddress,
    string MemberName,
    string MemberNumber,
    DateTimeOffset? MembershipActivatedAt,
    DateTimeOffset GeneratedAt);
