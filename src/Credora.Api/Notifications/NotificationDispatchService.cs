using Credora.Api.Email;
using Credora.Domain.Notifications;
using Credora.Infrastructure.Data;
using Credora.Infrastructure.Organization;
using Microsoft.EntityFrameworkCore;

namespace Credora.Api.Notifications;

public sealed class NotificationDispatchService(
    CredoraDbContext db,
    RequestOrganizationContext organization,
    IEmailDelivery emailDelivery,
    TimeProvider timeProvider,
    ILogger<NotificationDispatchService> logger)
{
    private static readonly TimeSpan ProcessingTimeout = TimeSpan.FromMinutes(3);

    public async Task<bool> ProcessNextAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        await FailAbandonedAttemptsAsync(now, cancellationToken);
        await db.NotificationMessages.IgnoreQueryFilters()
            .Where(x => x.Status == NotificationDeliveryStatus.Pending &&
                        x.AttemptCount >= NotificationRetrySchedule.MaximumAttempts)
            .ExecuteUpdateAsync(update => update
                .SetProperty(x => x.Status, NotificationDeliveryStatus.Failed)
                .SetProperty(x => x.NextAttemptAt, (DateTimeOffset?)null)
                .SetProperty(x => x.LastError, "Automatic delivery attempts exhausted.")
                .SetProperty(x => x.UpdatedAt, now),
                cancellationToken);

        var candidate = await db.NotificationMessages.IgnoreQueryFilters()
            .Where(x => x.Status == NotificationDeliveryStatus.Pending &&
                        x.AttemptCount < NotificationRetrySchedule.MaximumAttempts &&
                        (!x.NextAttemptAt.HasValue || x.NextAttemptAt <= now))
            .OrderBy(x => x.NextAttemptAt)
            .ThenBy(x => x.CreatedAt)
            .Select(x => new { x.Id, x.OrganizationId })
            .FirstOrDefaultAsync(cancellationToken);
        if (candidate is null) return false;

        var claimed = await db.NotificationMessages.IgnoreQueryFilters()
            .Where(x => x.Id == candidate.Id &&
                        x.OrganizationId == candidate.OrganizationId &&
                        x.Status == NotificationDeliveryStatus.Pending &&
                        x.AttemptCount < NotificationRetrySchedule.MaximumAttempts &&
                        (!x.NextAttemptAt.HasValue || x.NextAttemptAt <= now))
            .ExecuteUpdateAsync(update => update
                .SetProperty(x => x.Status, NotificationDeliveryStatus.Processing)
                .SetProperty(x => x.AttemptCount, x => x.AttemptCount + 1)
                .SetProperty(x => x.NextAttemptAt, (DateTimeOffset?)null)
                .SetProperty(x => x.ProcessingStartedAt, now)
                .SetProperty(x => x.UpdatedAt, now),
                cancellationToken);
        if (claimed == 0) return false;

        organization.SetOrganization(candidate.OrganizationId);
        var message = await db.NotificationMessages.SingleAsync(
            x => x.Id == candidate.Id,
            cancellationToken);
        var attempt = new NotificationDeliveryAttempt
        {
            OrganizationId = message.OrganizationId,
            NotificationMessageId = message.Id,
            AttemptNumber = message.AttemptCount,
            Outcome = NotificationAttemptOutcome.Started,
            StartedAt = now
        };
        db.NotificationDeliveryAttempts.Add(attempt);
        await db.SaveChangesAsync(cancellationToken);

        if (message.Channel != NotificationChannel.Email)
        {
            CompleteFailure(
                message,
                attempt,
                "Only email delivery is configured.",
                now,
                false);
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }

        try
        {
            var providerReference = await emailDelivery.SendNotificationAsync(
                message.Recipient,
                message.Subject,
                message.Body,
                cancellationToken);
            message.Status = NotificationDeliveryStatus.Sent;
            message.DeliveredAt = timeProvider.GetUtcNow();
            message.ProviderReference = Normalize(providerReference);
            message.LastError = null;
            message.DeliveryOutcomeUnknown = false;
            message.ProcessingStartedAt = null;
            attempt.Outcome = NotificationAttemptOutcome.Delivered;
            attempt.ProviderReference = message.ProviderReference;
            attempt.CompletedAt = message.DeliveredAt;
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (EmailDeliveryException exception)
        {
            logger.LogWarning(
                "Email delivery failed for notification {NotificationId} on attempt {AttemptNumber}.",
                message.Id,
                attempt.AttemptNumber);
            CompleteFailure(message, attempt, exception.Message, timeProvider.GetUtcNow(), exception.IsTransient);
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (FormatException)
        {
            CompleteFailure(
                message,
                attempt,
                "The recipient is not a valid email address.",
                timeProvider.GetUtcNow(),
                false);
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogError(
                "Email delivery outcome is unknown for notification {NotificationId}; provider error type was {ErrorType}.",
                message.Id,
                exception.GetType().Name);
            message.Status = NotificationDeliveryStatus.Failed;
            message.NextAttemptAt = null;
            message.LastError = "Delivery outcome is unknown; verify with the provider before retrying.";
            message.DeliveryOutcomeUnknown = true;
            message.ProcessingStartedAt = null;
            attempt.Outcome = NotificationAttemptOutcome.OutcomeUnknown;
            attempt.Error = message.LastError;
            attempt.CompletedAt = timeProvider.GetUtcNow();
            await db.SaveChangesAsync(cancellationToken);
        }

        return true;
    }

    private async Task FailAbandonedAttemptsAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        var staleBefore = now - ProcessingTimeout;
        var stale = await db.NotificationMessages.IgnoreQueryFilters()
            .Where(x => x.Status == NotificationDeliveryStatus.Processing &&
                        x.ProcessingStartedAt <= staleBefore)
            .Select(x => new { x.Id, x.OrganizationId })
            .ToListAsync(cancellationToken);

        foreach (var group in stale.GroupBy(x => x.OrganizationId))
        {
            var messageIds = group.Select(x => x.Id).ToArray();
            await db.NotificationDeliveryAttempts.IgnoreQueryFilters()
                .Where(x => x.OrganizationId == group.Key &&
                            messageIds.Contains(x.NotificationMessageId) &&
                            x.Outcome == NotificationAttemptOutcome.Started)
                .ExecuteUpdateAsync(update => update
                    .SetProperty(x => x.Outcome, NotificationAttemptOutcome.OutcomeUnknown)
                    .SetProperty(x => x.Error, "Delivery outcome is unknown; verify with the provider before retrying.")
                    .SetProperty(x => x.CompletedAt, now)
                    .SetProperty(x => x.UpdatedAt, now),
                    cancellationToken);
            await db.NotificationMessages.IgnoreQueryFilters()
                .Where(x => x.OrganizationId == group.Key &&
                            messageIds.Contains(x.Id) &&
                            x.Status == NotificationDeliveryStatus.Processing)
                .ExecuteUpdateAsync(update => update
                    .SetProperty(x => x.Status, NotificationDeliveryStatus.Failed)
                    .SetProperty(x => x.NextAttemptAt, (DateTimeOffset?)null)
                    .SetProperty(x => x.LastError, "Delivery outcome is unknown; verify with the provider before retrying.")
                    .SetProperty(x => x.DeliveryOutcomeUnknown, true)
                    .SetProperty(x => x.ProcessingStartedAt, (DateTimeOffset?)null)
                    .SetProperty(x => x.UpdatedAt, now),
                    cancellationToken);
        }
    }

    private static void CompleteFailure(
        NotificationMessage message,
        NotificationDeliveryAttempt attempt,
        string error,
        DateTimeOffset now,
        bool isTransient)
    {
        var retryDelay = isTransient
            ? NotificationRetrySchedule.DelayAfterFailure(attempt.AttemptNumber)
            : null;
        message.Status = retryDelay.HasValue
            ? NotificationDeliveryStatus.Pending
            : NotificationDeliveryStatus.Failed;
        message.NextAttemptAt = retryDelay.HasValue ? now.Add(retryDelay.Value) : null;
        message.LastError = error.Length <= 1000 ? error : error[..1000];
        message.DeliveryOutcomeUnknown = false;
        message.ProcessingStartedAt = null;
        attempt.Outcome = retryDelay.HasValue
            ? NotificationAttemptOutcome.RetryScheduled
            : NotificationAttemptOutcome.Failed;
        attempt.Error = message.LastError;
        attempt.CompletedAt = now;
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
