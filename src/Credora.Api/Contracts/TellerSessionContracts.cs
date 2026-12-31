namespace Credora.Api.Contracts;

public sealed record OpenTellerSessionRequest(
    Guid BranchBusinessDayId,
    string OpeningCash);

public sealed record CloseTellerSessionRequest(
    string ClosingCash,
    string? VarianceReason);

public sealed record CreateTellerCashTransferRequest(
    Guid FromTellerSessionId,
    Guid ToTellerSessionId,
    string Amount,
    string Reason);

public sealed record TellerCashTransferResponse(
    Guid Id,
    Guid BranchBusinessDayId,
    string BranchCode,
    string BranchName,
    DateOnly BusinessDate,
    Guid FromTellerSessionId,
    Guid FromTellerUserId,
    Guid ToTellerSessionId,
    Guid ToTellerUserId,
    string Amount,
    string CurrencyCode,
    string Reason,
    string Status,
    DateTimeOffset RequestedAt,
    Guid RequestedById,
    DateTimeOffset? ResolvedAt,
    Guid? ResolvedById,
    string? FromTellerDisplayName = null,
    string? ToTellerDisplayName = null);

public sealed record TellerSessionResponse(
    Guid Id,
    Guid BranchBusinessDayId,
    Guid BranchId,
    string BranchCode,
    string BranchName,
    DateOnly BusinessDate,
    Guid TellerUserId,
    string TellerDisplayName,
    DateTimeOffset OpenedAt,
    string OpeningCash,
    string ExpectedClosingCash,
    string CurrencyCode,
    bool IsClosed,
    DateTimeOffset? ClosedAt,
    Guid? ClosedById,
    string? ClosingCash,
    string? CashVariance,
    string? VarianceReason);
