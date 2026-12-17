namespace Credora.Api.Contracts;

public sealed record LoanApplicationSanctionResponse(
    Guid Id,
    decimal SanctionedAmount,
    int? TermMonths,
    string CurrencyCode,
    Guid SanctionedByUserId,
    DateTimeOffset SanctionedAt,
    string Notes);
