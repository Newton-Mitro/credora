using Credora.Domain.Memberships;

namespace Credora.Api.Contracts;

public sealed record MembershipApplicationResponse(
    Guid Id,
    Guid CustomerId,
    string ApplicationNumber,
    MembershipApplicationStatus Status,
    DateTimeOffset? SubmittedAt,
    Guid? SubmittedByUserId,
    Guid? ReviewedByUserId,
    DateTimeOffset? ReviewedAt,
    string? ReviewNotes,
    Guid? FinalReviewedByUserId,
    DateTimeOffset? FinalReviewedAt,
    string? FinalReviewNotes,
    DateTimeOffset CreatedAt,
    string? ReviewedByDisplayName = null,
    string? FinalReviewedByDisplayName = null);
