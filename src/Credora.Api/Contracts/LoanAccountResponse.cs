using Credora.Domain.Loans;

namespace Credora.Api.Contracts;

public sealed record LoanAccountSubledgerEntryResponse(
    Guid Id,
    LoanAccountSubledgerEntryType Type,
    decimal Amount,
    decimal PrincipalDelta,
    decimal InterestDelta,
    decimal ChargesDelta,
    string CurrencyCode,
    DateOnly TransactionDate,
    Guid JournalPostingId,
    Guid PostedByUserId,
    DateTimeOffset PostedAt,
    string Notes,
    Guid? RepaymentInstallmentId = null);

public sealed record LoanAccountResponse(
    Guid Id,
    string AccountReference,
    string CurrencyCode,
    decimal DisbursedPrincipal,
    decimal PrincipalOutstanding,
    decimal AccruedInterest,
    decimal OutstandingCharges,
    decimal TotalOutstanding,
    LoanAccountStatus Status,
    Guid? LoanProductPolicyVersionId,
    Guid? BranchId,
    DateTimeOffset OpenedAt,
    Guid OpenedByUserId,
    IReadOnlyList<LoanAccountSubledgerEntryResponse> SubledgerEntries,
    Guid? LoanReceivableAccountId = null,
    Guid? InterestIncomeAccountId = null,
    Guid? ProcessingFeeIncomeAccountId = null,
    Guid? LateFeeIncomeAccountId = null,
    Guid? WriteOffExpenseAccountId = null,
    IReadOnlyList<LoanAccountLifecycleActionResponse>? LifecycleActions = null);
