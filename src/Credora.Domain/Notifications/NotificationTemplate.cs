using Credora.Domain.Common;

namespace Credora.Domain.Notifications;

public sealed class NotificationTemplate : OrganizationScopedEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public NotificationChannel Channel { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}

public enum NotificationChannel
{
    Email,
    Sms,
    Push
}
