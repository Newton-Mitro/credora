using Credora.Domain.Notifications;

namespace Credora.Api.Contracts;

public sealed record EnqueueNotificationRequest(
    NotificationChannel Channel,
    string Recipient,
    string Subject,
    string Body,
    Guid IdempotencyKey);

public sealed record NotificationDeliveryAttemptResponse(
    Guid Id,
    int AttemptNumber,
    string Outcome,
    DateTimeOffset StartedAt,
    DateTimeOffset? CompletedAt,
    string? ProviderReference,
    string? Error);

public sealed record ResolveNotificationOutcomeRequest(
    bool Delivered,
    string? ProviderReference);
