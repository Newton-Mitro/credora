using Credora.Domain.Common;

namespace Credora.Domain.Notifications;

public enum NotificationChannel
{
    Email,
    Sms,
    Push
}

public sealed class NotificationMessage : OrganizationScopedEntity
{
    public NotificationChannel Channel { get; set; }
    public string Recipient { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public NotificationDeliveryStatus Status { get; set; } = NotificationDeliveryStatus.Pending;
    public int AttemptCount { get; set; }
    public DateTimeOffset? NextAttemptAt { get; set; }
    public DateTimeOffset? ProcessingStartedAt { get; set; }
    public DateTimeOffset? DeliveredAt { get; set; }
    public string? ProviderReference { get; set; }
    public string? LastError { get; set; }
    public bool DeliveryOutcomeUnknown { get; set; }
    public Guid IdempotencyKey { get; set; }
}

public enum NotificationDeliveryStatus
{
    Pending,
    Processing,
    Sent,
    Failed,
    Cancelled
}

public sealed class NotificationDeliveryAttempt : OrganizationScopedEntity
{
    public Guid NotificationMessageId { get; set; }
    public int AttemptNumber { get; set; }
    public NotificationAttemptOutcome Outcome { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public string? ProviderReference { get; set; }
    public string? Error { get; set; }
}

public enum NotificationAttemptOutcome
{
    Started,
    Delivered,
    RetryScheduled,
    Failed,
    OutcomeUnknown,
    ConfirmedDelivered,
    ConfirmedNotDelivered
}
