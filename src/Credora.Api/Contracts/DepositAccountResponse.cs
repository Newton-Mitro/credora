using Credora.Domain.Deposits;

namespace Credora.Api.Contracts;

public sealed record DepositAccountOpeningDecisionResponse(
    DepositAccountDecision Decision,
    Guid ApproverUserId,
    DateTimeOffset DecidedAt,
    string Notes,
    string? ApproverDisplayName = null);

public sealed record DepositAccountResponse(
    Guid Id,
    Guid CustomerId,
    string CustomerName,
    Guid DepositProductId,
    string DepositProductName,
    DepositProductType DepositProductType,
    string AccountReference,
    string CurrencyCode,
    decimal OpeningBalance,
    decimal CurrentBalance,
    Guid DepositProductPolicyVersionId,
    DepositAccountStatus Status,
    DateTimeOffset CreatedAt,
    Guid? CreatedById,
    DepositAccountOpeningDecisionResponse? OpeningDecision,
    Guid? BranchId = null);
