using Credora.Domain.Payments;

namespace Credora.Api.Contracts;

public sealed record CreatePaymentRequest(
    Guid? CustomerId,
    Guid? DepositAccountId,
    PaymentMethod Method,
    string Amount,
    string CurrencyCode,
    string? ProviderName,
    string? ProviderReference,
    Guid IdempotencyKey,
    string? Notes);

public sealed record ResolvePaymentRequest(string? Notes);
public sealed record RejectPaymentRequest(string Reason);
public sealed record ReconcilePaymentRequest(
    string ReconciliationReference,
    Guid? SettlementFundingAccountId = null);
public sealed record PaymentCallbackRequest(
    string CallbackKey,
    string ProviderReference,
    PaymentCallbackStatus Status,
    string PayloadHash,
    string? Notes);
public sealed record RefundPaymentRequest(
    string Amount,
    Guid IdempotencyKey,
    string? Notes);

public sealed record PaymentTransactionResponse(
    Guid Id,
    Guid? CustomerId,
    Guid? DepositAccountId,
    PaymentMethod Method,
    string Amount,
    string CurrencyCode,
    string Reference,
    string? ProviderName,
    string? ProviderReference,
    string? CallbackKey,
    PaymentTransactionStatus Status,
    DateTimeOffset RequestedAt,
    Guid RequestedById,
    DateTimeOffset? ResolvedAt,
    Guid? ResolvedById,
    string? Notes,
    string? RejectionReason,
    bool IsReconciled,
    DateTimeOffset? ReconciledAt,
    Guid? ReconciledById,
    string? ReconciliationReference,
    PaymentCallbackStatus CallbackStatus,
    DateTimeOffset? CallbackReceivedAt,
    string? CallbackPayloadHash,
    string RefundedAmount,
    Guid? ReversalIdempotencyKey,
    DateTimeOffset? RefundProcessedAt,
    Guid? RefundProcessedById,
    Guid? SettlementFundingAccountId = null,
    Guid? DepositLiabilityAccountId = null,
    Guid? SettlementJournalPostingId = null,
    Guid? RefundReversalJournalPostingId = null,
    string? RequestedByDisplayName = null,
    string? ResolvedByDisplayName = null);
