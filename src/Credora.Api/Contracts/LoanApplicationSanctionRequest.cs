using System.ComponentModel.DataAnnotations;

namespace Credora.Api.Contracts;

public sealed record LoanApplicationSanctionRequest(
    decimal SanctionedAmount,
    [param: Range(1, int.MaxValue)] int TermMonths,
    [param: Required, StringLength(1000, MinimumLength = 1)] string Notes);
