using Credora.Domain.Notifications;

namespace Credora.Api.Contracts;

public sealed record CreateNotificationTemplateRequest(
    string Code,
    string Name,
    NotificationChannel Channel,
    string Subject,
    string Body);

public sealed record EnqueueNotificationRequest(
    Guid? TemplateId,
    NotificationChannel Channel,
    string Recipient,
    string Subject,
    string Body,
    Guid IdempotencyKey);

public sealed record ResolveNotificationRequest(
    string? ProviderReference,
    string? Error);
