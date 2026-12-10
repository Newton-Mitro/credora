namespace Credora.Api.Contracts;

public sealed record LoanApplicationGuarantorResponse(
    Guid Id,
    Guid GuarantorCustomerId,
    string Relationship,
    string? Notes,
    Guid? RecordedByUserId,
    DateTimeOffset CreatedAt);
