using Microsoft.Extensions.Options;

namespace Credora.Api.Email;

public sealed class DevelopmentLogEmailDelivery(
    IOptions<SmtpEmailOptions> options,
    IHostEnvironment environment) : IEmailDelivery
{
    private static readonly SemaphoreSlim FileLock = new(1, 1);
    private readonly SmtpEmailOptions settings = options.Value;
    private readonly string logPath = Path.Combine(environment.ContentRootPath, "Logs", "emails.log");

    public bool IsConfigured =>
        Uri.TryCreate(settings.VerificationBaseUrl, UriKind.Absolute, out var baseUri) &&
        (baseUri.Scheme == Uri.UriSchemeHttp || baseUri.Scheme == Uri.UriSchemeHttps);

    public async Task SendOrganizationInvitationAsync(
        string recipient,
        string displayName,
        string organizationName,
        string roleName,
        Uri invitationUri,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken)
    {
        if (!IsConfigured)
        {
            throw new EmailDeliveryException(
                "The development email verification URL is not configured.",
                new InvalidOperationException());
        }

        var email = $"""
            [{DateTimeOffset.UtcNow:O}]
            To: {recipient}
            Subject: Invitation to join {organizationName}

            Hello {displayName},

            You have been invited to join {organizationName} as {roleName}.
            Accept the invitation and create your account here:
            {invitationUri}

            This link expires at {expiresAt:O}. If you were not expecting this invitation, you can ignore this email.
            {"".PadLeft(72, '-')}

            """;

        await FileLock.WaitAsync(cancellationToken);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);
            await File.AppendAllTextAsync(logPath, email, cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new EmailDeliveryException("The development email could not be written to the log file.", exception);
        }
        finally
        {
            FileLock.Release();
        }
    }

    public async Task SendLoginCodeAsync(
        string recipient,
        string code,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken)
    {
        if (!IsConfigured)
        {
            throw new EmailDeliveryException(
                "The development email verification URL is not configured.",
                new InvalidOperationException());
        }

        var email = $"""
            [{DateTimeOffset.UtcNow:O}]
            To: {recipient}
            Subject: Credora sign-in verification code

            Your Credora sign-in verification code is: {code}

            This code expires at {expiresAt:O} and can be used once. Do not share it.
            {"".PadLeft(72, '-')}

            """;

        await FileLock.WaitAsync(cancellationToken);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);
            await File.AppendAllTextAsync(logPath, email, cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new EmailDeliveryException("The development sign-in code could not be written to the log file.", exception);
        }
        finally
        {
            FileLock.Release();
        }
    }

    public async Task<string?> SendNotificationAsync(
        string recipient,
        string subject,
        string body,
        CancellationToken cancellationToken)
    {
        if (!IsConfigured)
        {
            throw new EmailDeliveryException(
                "The development email verification URL is not configured.",
                new InvalidOperationException());
        }

        var email = $"""
            [{DateTimeOffset.UtcNow:O}]
            To: {recipient}
            Subject: {subject}

            {body}
            {"".PadLeft(72, '-')}

            """;

        await FileLock.WaitAsync(cancellationToken);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);
            await File.AppendAllTextAsync(logPath, email, cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new EmailDeliveryException("The development email could not be written to the log file.", exception, true);
        }
        finally
        {
            FileLock.Release();
        }

        return null;
    }
}
