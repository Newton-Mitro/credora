using System.ComponentModel.DataAnnotations;

namespace Credora.Api.Contracts;

public sealed record LoanApplicationSanctionRequest(
    decimal SanctionedAmount,
    [param: Required, StringLength(1000, MinimumLength = 1)] string Notes);
