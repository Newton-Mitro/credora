namespace Credora.Api.Contracts;

public sealed record GeneralLedgerEntryResponse(
    Guid Id,
    Guid JournalVoucherId,
    DateOnly TransactionDate,
    DateOnly PostingDate,
    string VoucherDescription,
    string? Reference,
    string CurrencyCode,
    string AccountCode,
    string AccountName,
    string Side,
    string Amount);

public sealed record GeneralLedgerResponse(
    PagedResponse<GeneralLedgerEntryResponse> Entries,
    string TotalDebits,
    string TotalCredits);
