using Credora.Domain.Accounting;

namespace Credora.Api.Contracts;

public sealed record AccountBalanceRowResponse(
    Guid AccountId,
    string AccountCode,
    string AccountName,
    ChartAccountType AccountType,
    NormalBalance NormalBalance,
    string OpeningBalance,
    string PeriodDebits,
    string PeriodCredits,
    string ClosingBalance);

public sealed record AccountBalanceResponse(
    IReadOnlyList<AccountBalanceRowResponse> Rows);
