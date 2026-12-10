using Credora.Domain.Accounting;

namespace Credora.Api.Contracts;

public sealed record TrialBalanceRowResponse(
    Guid AccountId,
    string AccountCode,
    string AccountName,
    ChartAccountType AccountType,
    NormalBalance NormalBalance,
    string DebitBalance,
    string CreditBalance);

public sealed record TrialBalanceResponse(
    IReadOnlyList<TrialBalanceRowResponse> Rows,
    string TotalDebits,
    string TotalCredits,
    bool IsBalanced);
