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
