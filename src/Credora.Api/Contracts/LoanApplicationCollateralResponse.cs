namespace Credora.Api.Contracts;

public sealed record LoanApplicationCollateralResponse(
    Guid Id,
    Guid? OwnerCustomerId,
    string Type,
    string Description,
    string? Notes,
    Guid? RecordedByUserId,
    DateTimeOffset CreatedAt);
