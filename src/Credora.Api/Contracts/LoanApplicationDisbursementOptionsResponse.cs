namespace Credora.Api.Contracts;

public sealed record LoanApplicationDisbursementOptionsResponse(
    bool LoanReceivableAccountConfigured,
    IReadOnlyList<LoanDisbursementTellerSessionOption> TellerSessions,
    IReadOnlyList<LoanDisbursementBankAccountOption> BankAccounts);

public sealed record LoanDisbursementTellerSessionOption(
    Guid Id,
    string BranchCode,
    string BranchName,
    DateOnly BusinessDate,
    string CurrencyCode,
    decimal AvailableCash,
    Guid? CashAccountId = null);

public sealed record LoanDisbursementBankAccountOption(
    Guid Id,
    string Code,
    string Name);
