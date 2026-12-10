using System.Security.Cryptography;
using System.Globalization;
using Credora.Api.Email;
using Credora.Infrastructure.Data;
using Credora.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Credora.Api.Auth;

public enum MfaEmailOtpSendStatus
{
    Sent,
    RateLimited
}

public sealed record MfaEmailOtpSendResult(MfaEmailOtpSendStatus Status, int RetryAfterSeconds);

public sealed class MfaEmailOtpService(
    CredoraDbContext db,
    IEmailDelivery emailDelivery,
    MfaEmailOtpCodeHasher codeHasher,
    TimeProvider timeProvider)
{
    private static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan ResendCooldown = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan SendWindow = TimeSpan.FromHours(1);
    private const int MaximumSendsPerWindow = 5;
    private const int MaximumFailedAttempts = 5;

    public async Task<MfaEmailOtpSendResult> SendAsync(CredoraUser user, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(user.Email))
        {
            throw new InvalidOperationException("The account has no verified email address.");
        }

        var now = timeProvider.GetUtcNow();
        var challenge = await db.MfaEmailOtpChallenges
            .SingleOrDefaultAsync(x => x.UserId == user.Id, cancellationToken);
        if (challenge is not null)
        {
            var cooldownRemaining = ResendCooldown - (now - challenge.LastSentAt);
            if (cooldownRemaining > TimeSpan.Zero)
            {
                return RateLimited(cooldownRemaining);
            }

            if (now - challenge.SendWindowStartedAt >= SendWindow)
            {
                challenge.SendWindowStartedAt = now;
                challenge.SendsInWindow = 0;
            }
            else if (challenge.SendsInWindow >= MaximumSendsPerWindow)
            {
                return RateLimited(SendWindow - (now - challenge.SendWindowStartedAt));
            }
        }
        else
        {
            challenge = new MfaEmailOtpChallenge
            {
                UserId = user.Id,
                SendWindowStartedAt = now
            };
            db.MfaEmailOtpChallenges.Add(challenge);
        }

        var code = RandomNumberGenerator.GetInt32(1_000_000).ToString("D6", CultureInfo.InvariantCulture);
        var expiresAt = now.Add(CodeLifetime);
        challenge.CodeHash = codeHasher.Hash(user.Id, code);
        challenge.ExpiresAt = expiresAt;
        challenge.LastSentAt = now;
        challenge.SendsInWindow++;
        challenge.FailedAttempts = 0;
        challenge.Version++;

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.Entry(challenge).State = EntityState.Detached;
            return RateLimited(ResendCooldown);
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            db.Entry(challenge).State = EntityState.Detached;
            return RateLimited(ResendCooldown);
        }

        try
        {
            await emailDelivery.SendLoginCodeAsync(user.Email, code, expiresAt, cancellationToken);
        }
        catch (EmailDeliveryException)
        {
            challenge.CodeHash = codeHasher.Hash(user.Id, string.Empty);
            challenge.ExpiresAt = now;
            challenge.Version++;
            await db.SaveChangesAsync(cancellationToken);
            throw;
        }

        return new MfaEmailOtpSendResult(MfaEmailOtpSendStatus.Sent, (int)ResendCooldown.TotalSeconds);
    }

    public async Task<bool> VerifyAsync(
        CredoraUser user,
        string code,
        CancellationToken cancellationToken)
    {
        var challenge = await db.MfaEmailOtpChallenges
            .SingleOrDefaultAsync(x => x.UserId == user.Id, cancellationToken);
        if (challenge is null) return false;

        var now = timeProvider.GetUtcNow();
        var isValid = challenge.ExpiresAt > now &&
            challenge.FailedAttempts < MaximumFailedAttempts &&
            codeHasher.Verify(user.Id, code, challenge.CodeHash);

        if (isValid)
        {
            challenge.CodeHash = codeHasher.Hash(user.Id, string.Empty);
            challenge.ExpiresAt = now;
            challenge.FailedAttempts = 0;
        }
        else
        {
            challenge.FailedAttempts++;
            if (challenge.FailedAttempts >= MaximumFailedAttempts || challenge.ExpiresAt <= now)
            {
                challenge.CodeHash = codeHasher.Hash(user.Id, string.Empty);
                challenge.ExpiresAt = now;
            }
        }

        challenge.Version++;
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.Entry(challenge).State = EntityState.Detached;
            return false;
        }

        return isValid;
    }

    private static MfaEmailOtpSendResult RateLimited(TimeSpan retryAfter)
    {
        var seconds = Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds));
        return new MfaEmailOtpSendResult(MfaEmailOtpSendStatus.RateLimited, seconds);
    }

    private static bool IsUniqueViolation(DbUpdateException exception) =>
        exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation
        };
}
