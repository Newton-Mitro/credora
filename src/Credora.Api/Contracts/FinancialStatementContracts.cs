namespace Credora.Api.Contracts;

public sealed record FinancialStatementAccountLine(
    Guid AccountId,
    string AccountCode,
    string AccountName,
    string Amount);

public sealed record BalanceSheetResponse(
    IReadOnlyList<FinancialStatementAccountLine> Assets,
    IReadOnlyList<FinancialStatementAccountLine> Liabilities,
    IReadOnlyList<FinancialStatementAccountLine> Equity,
    string TotalAssets,
    string TotalLiabilities,
    string TotalEquity,
    string CurrentPeriodNetIncome,
    bool IsBalanced);

public sealed record IncomeStatementResponse(
    IReadOnlyList<FinancialStatementAccountLine> Income,
    IReadOnlyList<FinancialStatementAccountLine> Expenses,
    string TotalIncome,
    string TotalExpenses,
    string NetIncome);

public sealed record FinancialStatementResponse(
    IncomeStatementResponse IncomeStatement,
    BalanceSheetResponse BalanceSheet);
