namespace Credora.Api.Contracts;

public sealed record DashboardReportResponse(
    int BranchCount,
    int CustomerCount,
    int ActiveMemberCount,
    int DepositAccountCount,
    int LoanApplicationCount,
    int EmployeeCount,
    int PendingPayrollRunCount,
    string PostedLedgerDebits,
    string PostedLedgerCredits,
    bool LedgerBalanced);

public sealed record BranchReportOption(
    Guid Id,
    string Code,
    string Name);

public sealed record BranchReportResponse(
    Guid? BranchId,
    string? BranchCode,
    string? BranchName,
    int BusinessDayCount,
    int OpenBusinessDayCount,
    int TellerSessionCount,
    int OpenTellerSessionCount,
    int CashTransactionCount,
    int PendingCashTransactionCount,
    int PostedCashTransactionCount,
    int RejectedCashTransactionCount,
    string PostedDepositAmount,
    string PostedWithdrawalAmount,
    int CashTransferCount,
    int PendingCashTransferCount,
    int AcceptedCashTransferCount,
    int CancelledCashTransferCount,
    string AcceptedCashTransferAmount);

public sealed record LoanPortfolioReportResponse(
    Guid? BranchId,
    string? BranchCode,
    string BranchName,
    DateOnly AsOfDate,
    int ActiveAccountCount,
    int ClosedAccountCount,
    int OverdueAccountCount,
    string DisbursedPrincipal,
    string PrincipalOutstanding,
    string AccruedInterest,
    string OutstandingCharges,
    string TotalOutstanding,
    string ConfirmedCollections,
    string OverduePrincipal,
    string OverdueInterest,
    string OverdueCharges,
    string LedgerReceivableBalance,
    bool LedgerReconciled,
    IReadOnlyList<LoanArrearsBucketResponse> ArrearsBuckets);

public sealed record LoanArrearsBucketResponse(
    string Label,
    int AccountCount,
    string Amount);

public sealed record LoanArrearsTrendResponse(
    Guid? BranchId,
    string? BranchCode,
    string BranchName,
    DateOnly FromDate,
    DateOnly ToDate,
    IReadOnlyList<LoanArrearsTrendPointResponse> Points);

public sealed record LoanArrearsTrendPointResponse(
    DateOnly SnapshotDate,
    int AccountCount,
    string PrincipalOverdue,
    string InterestOverdue,
    string ChargesOverdue,
    string TotalOverdue,
    IReadOnlyList<LoanArrearsTrendBucketResponse> Buckets);

public sealed record LoanArrearsTrendBucketResponse(
    string Label,
    int AccountCount,
    string Amount);
