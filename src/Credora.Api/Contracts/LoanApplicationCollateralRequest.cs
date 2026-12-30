using System.ComponentModel.DataAnnotations;
using Credora.Domain.Loans;

namespace Credora.Api.Contracts;

public sealed record LoanApplicationCollateralRequest(
    [param: Required, StringLength(100, MinimumLength = 1)] string Type,
    [param: Required, StringLength(1000, MinimumLength = 1)] string Description,
    Guid? OwnerCustomerId,
    [param: StringLength(1000)] string? Notes,
    LoanApplicationCollateralSource Source = LoanApplicationCollateralSource.Other,
    Guid? ShareAccountId = null,
    Guid? DepositAccountId = null,
    decimal? PledgedAmount = null);
