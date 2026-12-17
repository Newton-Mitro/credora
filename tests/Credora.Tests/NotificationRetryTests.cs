using Credora.Api.Authorization;
using Credora.Api.Contracts;
using Credora.Api.Controllers;
using Credora.Api.Notifications;
using Credora.Application.Abstractions;
using Credora.Domain.Notifications;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Credora.Tests;

public sealed class NotificationRetryTests
{
    [Theory]
    [InlineData(1, 60)]
    [InlineData(2, 300)]
    [InlineData(3, 900)]
    [InlineData(4, 3600)]
    public void RetryScheduleUsesConfiguredBoundedBackoff(int attemptNumber, int expectedSeconds)
    {
        Assert.Equal(
            TimeSpan.FromSeconds(expectedSeconds),
            NotificationRetrySchedule.DelayAfterFailure(attemptNumber));
    }

    [Fact]
    public void RetryScheduleStopsAfterFiveAttempts()
    {
        Assert.Null(NotificationRetrySchedule.DelayAfterFailure(5));
        Assert.Null(NotificationRetrySchedule.DelayAfterFailure(6));
    }

    [Fact]
    public async Task RetryEndpointRequeuesRetryableFailureWithoutResettingHistoryCount()
    {
        var organizationId = Guid.NewGuid();
        var actor = new TestOrganizationActor(organizationId);
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = new CredoraDbContext(
            options,
            actor,
            actor,
            new EphemeralDataProtectionProvider());
        var message = new NotificationMessage
        {
            OrganizationId = organizationId,
            Channel = NotificationChannel.Email,
            Recipient = "recipient@example.test",
            Subject = "Subject",
            Body = "Body",
            Status = NotificationDeliveryStatus.Failed,
            AttemptCount = 2,
            LastError = "Temporary provider failure",
            IdempotencyKey = Guid.NewGuid()
        };
        db.NotificationMessages.Add(message);
        await db.SaveChangesAsync();

        var result = await new NotificationsController(db, actor, actor)
            .Retry(message.Id, CancellationToken.None);

        var retried = Assert.IsType<NotificationMessage>(Assert.IsType<OkObjectResult>(result.Result).Value);
        Assert.Equal(NotificationDeliveryStatus.Pending, retried.Status);
        Assert.Equal(2, retried.AttemptCount);
        Assert.NotNull(retried.NextAttemptAt);
        Assert.Null(retried.LastError);
    }

    [Fact]
    public async Task RetryEndpointRefusesUnknownDeliveryOutcome()
    {
        var organizationId = Guid.NewGuid();
        var actor = new TestOrganizationActor(organizationId);
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = new CredoraDbContext(
            options,
            actor,
            actor,
            new EphemeralDataProtectionProvider());
        var message = new NotificationMessage
        {
            OrganizationId = organizationId,
            Channel = NotificationChannel.Email,
            Recipient = "recipient@example.test",
            Subject = "Subject",
            Body = "Body",
            Status = NotificationDeliveryStatus.Failed,
            AttemptCount = 1,
            DeliveryOutcomeUnknown = true,
            IdempotencyKey = Guid.NewGuid()
        };
        db.NotificationMessages.Add(message);
        await db.SaveChangesAsync();

        var result = await new NotificationsController(db, actor, actor)
            .Retry(message.Id, CancellationToken.None);

        Assert.IsType<ConflictObjectResult>(result.Result);
        Assert.Equal(NotificationDeliveryStatus.Failed, message.Status);
    }

    [Fact]
    public async Task EnqueueRejectsUnsupportedNotificationChannels()
    {
        var organizationId = Guid.NewGuid();
        var actor = new TestOrganizationActor(organizationId);
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = new CredoraDbContext(
            options,
            actor,
            actor,
            new EphemeralDataProtectionProvider());

        var result = await new NotificationsController(db, actor, actor).Enqueue(
            new EnqueueNotificationRequest(
                null,
                NotificationChannel.Sms,
                "recipient@example.test",
                "Subject",
                "Body",
                Guid.NewGuid()),
            CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Empty(await db.NotificationMessages.ToListAsync());
    }

    [Fact]
    public async Task ResolvingUnknownNonDeliveryAllowsAnAuditedRetry()
    {
        var organizationId = Guid.NewGuid();
        var actor = new TestOrganizationActor(organizationId);
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = new CredoraDbContext(
            options,
            actor,
            actor,
            new EphemeralDataProtectionProvider());
        var message = new NotificationMessage
        {
            OrganizationId = organizationId,
            Channel = NotificationChannel.Email,
            Recipient = "recipient@example.test",
            Subject = "Subject",
            Body = "Body",
            Status = NotificationDeliveryStatus.Failed,
            AttemptCount = 1,
            DeliveryOutcomeUnknown = true,
            IdempotencyKey = Guid.NewGuid()
        };
        db.NotificationMessages.Add(message);
        await db.SaveChangesAsync();
        var controller = new NotificationsController(db, actor, actor);

        var resolution = await controller.ResolveOutcome(
            message.Id,
            new ResolveNotificationOutcomeRequest(false, null),
            CancellationToken.None);
        var resolved = Assert.IsType<NotificationMessage>(
            Assert.IsType<OkObjectResult>(resolution.Result).Value);
        Assert.False(resolved.DeliveryOutcomeUnknown);
        Assert.Equal(NotificationDeliveryStatus.Failed, resolved.Status);

        var historyResult = await controller.GetAttempts(message.Id, CancellationToken.None);
        var history = Assert.IsType<NotificationDeliveryAttemptResponse[]>(
            Assert.IsType<OkObjectResult>(historyResult.Result).Value);
        Assert.Equal("ConfirmedNotDelivered", Assert.Single(history).Outcome);

        var retry = await controller.Retry(message.Id, CancellationToken.None);
        var requeued = Assert.IsType<NotificationMessage>(Assert.IsType<OkObjectResult>(retry.Result).Value);
        Assert.Equal(NotificationDeliveryStatus.Pending, requeued.Status);
    }

    private sealed class TestOrganizationActor(Guid organizationId) :
        IOrganizationContext,
        ICurrentActorContext
    {
        public Guid? OrganizationId => organizationId;
        public bool HasOrganization => true;
        public Guid? UserId { get; } = Guid.NewGuid();
    }
}
