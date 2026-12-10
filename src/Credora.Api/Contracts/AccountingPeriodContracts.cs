namespace Credora.Api.Contracts;

public sealed record CreateAccountingPeriodRequest(
    string Code,
    string Name,
    DateOnly StartDate,
    DateOnly EndDate);

public sealed record AccountingPeriodResponse(
    Guid Id,
    string Code,
    string Name,
    DateOnly StartDate,
    DateOnly EndDate,
    bool IsClosed,
    DateTimeOffset? ClosedAt,
    Guid? ClosedById,
    Guid? CreatedById);
