namespace Credora.Infrastructure.Identity;

public sealed class MfaEmailOtpChallenge
{
    public Guid UserId { get; set; }
    public string CodeHash { get; set; } = string.Empty;
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset LastSentAt { get; set; }
    public DateTimeOffset SendWindowStartedAt { get; set; }
    public int SendsInWindow { get; set; }
    public int FailedAttempts { get; set; }
    public int Version { get; set; }
}
