namespace Credora.Api.Contracts;

public sealed record LoanApplicationSanctionResponse(
    Guid Id,
    decimal SanctionedAmount,
    string CurrencyCode,
    Guid SanctionedByUserId,
    DateTimeOffset SanctionedAt,
    string Notes);
