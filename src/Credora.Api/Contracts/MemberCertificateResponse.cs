namespace Credora.Api.Contracts;

public sealed record MemberCertificateResponse(
    string OrganizationName,
    string OrganizationCode,
    string? OrganizationRegistrationNumber,
    string? OrganizationAddress,
    string MemberName,
    string MemberNumber,
    DateTimeOffset? MembershipActivatedAt,
    DateTimeOffset GeneratedAt,
    IReadOnlyList<MemberCertificateAccountResponse> Accounts);

public sealed record MemberCertificateAccountResponse(
    string AccountType,
    string AccountReference,
    string ProductName,
    string CurrencyCode,
    decimal CurrentBalance);
