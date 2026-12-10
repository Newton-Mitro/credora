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
    IReadOnlyList<ShareSubscriptionResponse> ShareSubscriptions);

public sealed record ShareSubscriptionResponse(
    Guid Id,
    Guid MembershipApplicationId,
    Guid ShareProductId,
    string ShareProductCode,
    string ShareProductName,
    string ShareClass,
    decimal Units,
    decimal UnitValue,
    decimal TotalValue,
    string CurrencyCode,
    ShareSubscriptionStatus Status,
    Guid RequestedByUserId,
    DateTimeOffset CreatedAt,
    Guid? DecidedByUserId,
    DateTimeOffset? DecidedAt,
    string? DecisionNotes);
