using System.ComponentModel.DataAnnotations;
using Credora.Domain.Loans;

namespace Credora.Api.Contracts;

public sealed record LoanApplicationCollateralResponse(
    Guid Id,
    Guid? OwnerCustomerId,
    string Type,
    string Description,
    string? Notes,
    Guid? RecordedByUserId,
    DateTimeOffset CreatedAt,
    LoanApplicationCollateralSource Source = LoanApplicationCollateralSource.Other,
    Guid? ShareAccountId = null,
    Guid? DepositAccountId = null,
    decimal? PledgedAmount = null,
    string? PledgedCurrencyCode = null,
    DateTimeOffset? ReleasedAt = null,
    Guid? ReleasedByUserId = null,
    string? ReleaseNotes = null);

public sealed record LoanCollateralAccountOptionResponse(
    Guid Id,
    string AccountReference,
    string ProductName,
    string CurrencyCode,
    decimal CurrentValue,
    decimal AlreadyPledgedAmount,
    decimal AvailableAmount);

public sealed record LoanApplicationCollateralOptionsResponse(
    IReadOnlyList<LoanCollateralAccountOptionResponse> ShareAccounts,
    IReadOnlyList<LoanCollateralAccountOptionResponse> DepositAccounts);

public sealed record ReleaseLoanApplicationCollateralRequest(
    [property: Required, StringLength(1000, MinimumLength = 1)] string Notes);
