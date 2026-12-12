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
public sealed record ReconcilePaymentRequest(string ReconciliationReference);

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
    string? ReconciliationReference);
