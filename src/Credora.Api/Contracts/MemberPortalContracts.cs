using Credora.Domain.Deposits;
using Credora.Domain.Loans;

namespace Credora.Api.Contracts;

public sealed record MemberLoginRequest(
    string Email,
    string Password,
    string? AuthenticatorCode);

public sealed record MemberProfileResponse(
    Guid MemberId,
    Guid CustomerId,
    string MemberNumber,
    string DisplayName,
    string OrganizationName);

public sealed record MemberDepositAccountResponse(
    Guid Id,
    string AccountReference,
    string ProductName,
    string CurrencyCode,
    DepositAccountStatus Status,
    string CurrentBalance);

public sealed record MemberDepositTransactionResponse(
    Guid Id,
    DateTimeOffset TransactionDate,
    string Type,
    string Amount,
    string Reference,
    string Status);

public sealed record MemberLoanSummaryResponse(
    Guid Id,
    string ApplicationNumber,
    LoanApplicationStatus Status,
    string RequestedAmount,
    string CurrencyCode,
    string? SanctionedAmount,
    string? DisbursedAmount);

public sealed record MemberPortalAccountSummary(
    Guid MemberId,
    Guid UserId,
    bool IsActive,
    string? UserDisplayName = null);

public sealed record ProvisionMemberPortalRequest(Guid UserId);
