using Credora.Domain.Loans;

namespace Credora.Api.Contracts;

public sealed record LoanApplicationRepaymentScheduleResponse(
    Guid Id,
    decimal TotalPrincipal,
    string CurrencyCode,
    Guid RecordedByUserId,
    DateTimeOffset RecordedAt,
    string Notes,
    IReadOnlyList<LoanApplicationRepaymentInstallmentResponse> Installments,
    decimal TotalInterest = 0m,
    int? TermMonths = null,
    int GracePeriodDays = 0,
    bool PolicyGenerated = false,
    decimal? LateFeePercent = null);

public sealed record LoanApplicationRepaymentInstallmentResponse(
    Guid Id,
    int InstallmentNumber,
    DateOnly DueDate,
    decimal PrincipalAmount,
    IReadOnlyList<LoanApplicationRepaymentEntryResponse> RepaymentEntries,
    decimal InterestAmount = 0m,
    decimal LateFeeAmount = 0m);

public sealed record LoanApplicationRepaymentEntryResponse(
    Guid Id,
    Guid IdempotencyKey,
    decimal Amount,
    DateOnly PaymentDate,
    Guid RecordedByUserId,
    DateTimeOffset RecordedAt,
    string Notes,
    LoanApplicationRepaymentReceiptConfirmationResponse? ReceiptConfirmation,
    LoanRepaymentChannel Channel = LoanRepaymentChannel.BankTransfer,
    Guid? FundingAccountId = null,
    Guid? TellerSessionId = null,
    string? BankTransferReference = null,
    bool IsReversed = false,
    Guid? ReversalJournalPostingId = null,
    Guid? ReversedByUserId = null,
    DateTimeOffset? ReversedAt = null);

public sealed record LoanApplicationRepaymentReceiptConfirmationResponse(
    Guid Id,
    Guid ConfirmedByUserId,
    DateTimeOffset ConfirmedAt,
    string EvidenceNotes);
