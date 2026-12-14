using Credora.Domain.Customers;

namespace Credora.Api.Contracts;

public sealed record CustomerKycReviewResponse(
    Guid Id,
    Guid CustomerId,
    Guid ReviewerUserId,
    string? ReviewerName,
    CustomerKycDecision Decision,
    string EvidenceSummary,
    string? Notes,
    DateTimeOffset ReviewedAt);
