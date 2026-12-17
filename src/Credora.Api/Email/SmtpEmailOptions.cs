using System.Net.Mail;

namespace Credora.Api.Email;

public sealed class SmtpEmailOptions
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public bool EnableStartTls { get; set; } = true;
    public string? Username { get; set; }
    public string? Password { get; set; }
    public string FromAddress { get; set; } = string.Empty;
    public string FromName { get; set; } = "Credora";
    public string VerificationBaseUrl { get; set; } = string.Empty;

    public bool IsSmtpConfigured()
    {
        var hasUsername = !string.IsNullOrWhiteSpace(Username);
        var hasPassword = !string.IsNullOrWhiteSpace(Password);
        return !string.IsNullOrWhiteSpace(Host) &&
            Port is > 0 and <= 65535 &&
            hasUsername == hasPassword &&
            MailAddress.TryCreate(FromAddress, out _);
    }

    public bool IsConfigured() =>
        IsSmtpConfigured() &&
        Uri.TryCreate(VerificationBaseUrl, UriKind.Absolute, out var baseUri) &&
        (baseUri.Scheme == Uri.UriSchemeHttp || baseUri.Scheme == Uri.UriSchemeHttps);
}
