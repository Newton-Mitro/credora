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
