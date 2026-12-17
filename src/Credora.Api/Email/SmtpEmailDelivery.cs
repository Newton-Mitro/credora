using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;

namespace Credora.Api.Email;

public sealed class SmtpEmailDelivery(IOptions<SmtpEmailOptions> options) : IEmailDelivery
{
    private readonly SmtpEmailOptions settings = options.Value;

    public bool IsConfigured => settings.IsConfigured();

    public async Task SendOrganizationInvitationAsync(
        string recipient,
        string displayName,
        string organizationName,
        string roleName,
        Uri invitationUri,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken)
    {
        await SendAsync(
            recipient,
            $"Invitation to join {organizationName}",
            $"""
                Hello {displayName},

                You have been invited to join {organizationName} as {roleName}.
                Accept the invitation and create your account here:
                {invitationUri}

                This link expires at {expiresAt:O}. If you were not expecting this invitation, you can ignore this email.
                """,
            cancellationToken);
    }

    public Task SendLoginCodeAsync(
        string recipient,
        string code,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken) =>
        SendAsync(
            recipient,
            "Credora sign-in verification code",
            $"""
                Your Credora sign-in verification code is: {code}

                This code expires at {expiresAt:O} and can be used once. Do not share it.
                """,
            cancellationToken);

    public async Task<string?> SendNotificationAsync(
        string recipient,
        string subject,
        string body,
        CancellationToken cancellationToken)
    {
        await SendAsync(recipient, subject, body, cancellationToken);
        return null;
    }

    private async Task SendAsync(
        string recipient,
        string subject,
        string body,
        CancellationToken cancellationToken)
    {
        if (!settings.IsSmtpConfigured())
        {
            throw new EmailDeliveryException("SMTP email delivery is not configured.", new InvalidOperationException());
        }

        using var message = new MailMessage
        {
            From = new MailAddress(settings.FromAddress, settings.FromName),
            Subject = subject,
            Body = body,
            IsBodyHtml = false
        };
        message.To.Add(new MailAddress(recipient));

        using var client = new SmtpClient(settings.Host, settings.Port)
        {
            EnableSsl = settings.EnableStartTls,
            DeliveryMethod = SmtpDeliveryMethod.Network
        };
        if (!string.IsNullOrWhiteSpace(settings.Username))
        {
            client.Credentials = new NetworkCredential(settings.Username, settings.Password);
        }

        try
        {
            await client.SendMailAsync(message, cancellationToken);
        }
        catch (SmtpException exception)
        {
            var statusCode = (int)exception.StatusCode;
            var isTransient = statusCode is >= 400 and < 500;
            throw new EmailDeliveryException("The email could not be delivered.", exception, isTransient);
        }
    }
}
