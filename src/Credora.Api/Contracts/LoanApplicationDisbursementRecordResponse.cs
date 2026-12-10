namespace Credora.Api.Contracts;

public sealed record LoanApplicationDisbursementRecordResponse(
    Guid Id,
    decimal Amount,
    string CurrencyCode,
    Guid RecordedByUserId,
    DateTimeOffset RecordedAt,
    string Notes);
