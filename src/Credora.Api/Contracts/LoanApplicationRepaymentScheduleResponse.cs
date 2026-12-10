namespace Credora.Api.Contracts;

public sealed record LoanApplicationRepaymentScheduleResponse(
    Guid Id,
    decimal TotalPrincipal,
    string CurrencyCode,
    Guid RecordedByUserId,
    DateTimeOffset RecordedAt,
    string Notes,
    IReadOnlyList<LoanApplicationRepaymentInstallmentResponse> Installments);

public sealed record LoanApplicationRepaymentInstallmentResponse(
    Guid Id,
    int InstallmentNumber,
    DateOnly DueDate,
    decimal PrincipalAmount,
    IReadOnlyList<LoanApplicationRepaymentEntryResponse> RepaymentEntries);

public sealed record LoanApplicationRepaymentEntryResponse(
    Guid Id,
    Guid IdempotencyKey,
    decimal Amount,
    DateOnly PaymentDate,
    Guid RecordedByUserId,
    DateTimeOffset RecordedAt,
    string Notes,
    LoanApplicationRepaymentReceiptConfirmationResponse? ReceiptConfirmation);

public sealed record LoanApplicationRepaymentReceiptConfirmationResponse(
    Guid Id,
    Guid ConfirmedByUserId,
    DateTimeOffset ConfirmedAt,
    string EvidenceNotes);
