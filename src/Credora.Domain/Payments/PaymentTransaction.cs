using Credora.Domain.Common;
using Credora.Domain.Customers;
using Credora.Domain.Deposits;
using Credora.Domain.Organizations;

namespace Credora.Domain.Payments;

public enum PaymentMethod
{
    Cash,
    Bank,
    Cheque,
    MobileFinancialService,
    Gateway
}

public enum PaymentTransactionStatus
{
    Pending,
    Confirmed,
    Rejected,
    Reversed
}

public enum PaymentCallbackStatus
{
    None,
    Pending,
    Confirmed,
    Rejected,
    Failed
}

public sealed class PaymentTransaction : OrganizationScopedEntity
{
    public Guid? CustomerId { get; set; }
    public Guid? DepositAccountId { get; set; }
    public PaymentMethod Method { get; set; }
    public decimal Amount { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public string Reference { get; set; } = string.Empty;
    public string? ProviderName { get; set; }
    public string? ProviderReference { get; set; }
    public string? CallbackKey { get; set; }
    public Guid IdempotencyKey { get; set; }
    public PaymentTransactionStatus Status { get; set; }
    public DateTimeOffset RequestedAt { get; set; }
    public Guid RequestedById { get; set; }
    public DateTimeOffset? ResolvedAt { get; set; }
    public Guid? ResolvedById { get; set; }
    public string? Notes { get; set; }
    public string? RejectionReason { get; set; }
    public bool IsReconciled { get; set; }
    public DateTimeOffset? ReconciledAt { get; set; }
    public Guid? ReconciledById { get; set; }
    public string? ReconciliationReference { get; set; }
    public PaymentCallbackStatus CallbackStatus { get; set; } =
        PaymentCallbackStatus.None;
    public DateTimeOffset? CallbackReceivedAt { get; set; }
    public string? CallbackPayloadHash { get; set; }
    public decimal RefundedAmount { get; set; }
    public Guid? ReversalIdempotencyKey { get; set; }
    public DateTimeOffset? RefundProcessedAt { get; set; }
    public Guid? RefundProcessedById { get; set; }
    public Guid? SettlementFundingAccountId { get; set; }
    public Guid? DepositLiabilityAccountId { get; set; }
    public Guid? SettlementJournalPostingId { get; set; }
    public Guid? RefundReversalJournalPostingId { get; set; }
    public Customer? Customer { get; set; }
    public DepositAccount? DepositAccount { get; set; }
    public Organization? Organization { get; set; }
}
