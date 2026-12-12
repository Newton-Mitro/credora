using Credora.Domain.Common;

namespace Credora.Domain.Notifications;

public sealed class NotificationMessage : OrganizationScopedEntity
{
    public Guid? TemplateId { get; set; }
    public NotificationChannel Channel { get; set; }
    public string Recipient { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public NotificationDeliveryStatus Status { get; set; } = NotificationDeliveryStatus.Pending;
    public int AttemptCount { get; set; }
    public DateTimeOffset? NextAttemptAt { get; set; }
    public DateTimeOffset? DeliveredAt { get; set; }
    public string? ProviderReference { get; set; }
    public string? LastError { get; set; }
    public Guid IdempotencyKey { get; set; }
}

public enum NotificationDeliveryStatus
{
    Pending,
    Sent,
    Failed,
    Cancelled
}
