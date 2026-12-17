namespace Credora.Api.Email;

public interface IEmailDelivery
{
    bool IsConfigured { get; }

    Task SendOrganizationInvitationAsync(
        string recipient,
        string displayName,
        string organizationName,
        string roleName,
        Uri invitationUri,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken);

    Task SendLoginCodeAsync(
        string recipient,
        string code,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken);

    Task<string?> SendNotificationAsync(
        string recipient,
        string subject,
        string body,
        CancellationToken cancellationToken);
}

public sealed class EmailDeliveryException(
    string message,
    Exception innerException,
    bool isTransient = false) : Exception(message, innerException)
{
    public bool IsTransient { get; } = isTransient;
}
