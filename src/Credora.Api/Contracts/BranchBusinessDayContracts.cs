namespace Credora.Api.Contracts;

public sealed record OpenBranchBusinessDayRequest(
    Guid? BranchId,
    DateOnly BusinessDate);

public sealed record CloseBranchBusinessDayRequest(
    string? CashVarianceAcknowledgementReason);

public sealed record BranchBusinessDayResponse(
    Guid Id,
    Guid BranchId,
    string BranchCode,
    string BranchName,
    DateOnly BusinessDate,
    bool IsClosed,
    DateTimeOffset OpenedAt,
    Guid? OpenedById,
    DateTimeOffset? ClosedAt,
    Guid? ClosedById,
    string ExpectedCashTotal,
    string CountedCashTotal,
    string CashVarianceTotal,
    int TellerSessionCount,
    int OpenTellerSessionCount,
    int CashVarianceCount,
    string? CashVarianceAcknowledgementReason,
    string? ClosedByDisplayName = null);
