using System.Security.Cryptography;
using Credora.Api.Auth;
using Credora.Api.Email;
using Credora.Application.Abstractions;
using Credora.Infrastructure.Data;
using Credora.Infrastructure.Identity;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace Credora.Tests;

public sealed class MfaEmailOtpServiceTests
{
    [Fact]
    public async Task EmailCodeCanBeUsedOnlyOnce()
    {
        var (db, user, service, delivery, _) = await CreateService();

        var send = await service.SendAsync(user, CancellationToken.None);

        Assert.Equal(MfaEmailOtpSendStatus.Sent, send.Status);
        Assert.Equal(6, delivery.Code.Length);
        Assert.NotEqual(delivery.Code, (await db.MfaEmailOtpChallenges.SingleAsync()).CodeHash);
        Assert.True(await service.VerifyAsync(user, delivery.Code, CancellationToken.None));
        Assert.False(await service.VerifyAsync(user, delivery.Code, CancellationToken.None));
    }

    [Fact]
    public async Task ExpiredEmailCodeIsRejected()
    {
        var (db, user, service, delivery, clock) = await CreateService();
        await service.SendAsync(user, CancellationToken.None);
        clock.Advance(TimeSpan.FromMinutes(10));

        Assert.False(await service.VerifyAsync(user, delivery.Code, CancellationToken.None));
        Assert.True((await db.MfaEmailOtpChallenges.SingleAsync()).ExpiresAt <= clock.GetUtcNow());
    }

    [Fact]
    public async Task EmailCodeSendsAreRateLimitedByCooldownAndHourlyMaximum()
    {
        var (_, user, service, delivery, clock) = await CreateService();
        Assert.Equal(MfaEmailOtpSendStatus.Sent, (await service.SendAsync(user, CancellationToken.None)).Status);
        Assert.Equal(MfaEmailOtpSendStatus.RateLimited, (await service.SendAsync(user, CancellationToken.None)).Status);

        for (var sendCount = 1; sendCount < 5; sendCount++)
        {
            clock.Advance(TimeSpan.FromSeconds(60));
            Assert.Equal(MfaEmailOtpSendStatus.Sent, (await service.SendAsync(user, CancellationToken.None)).Status);
        }

        clock.Advance(TimeSpan.FromSeconds(60));
        Assert.Equal(MfaEmailOtpSendStatus.RateLimited, (await service.SendAsync(user, CancellationToken.None)).Status);
        Assert.Equal(5, delivery.SendCount);
    }

    [Fact]
    public async Task FiveInvalidCodesInvalidateTheEmailChallenge()
    {
        var (_, user, service, delivery, _) = await CreateService();
        await service.SendAsync(user, CancellationToken.None);

        for (var attempt = 0; attempt < 5; attempt++)
        {
            Assert.False(await service.VerifyAsync(user, "000000", CancellationToken.None));
        }

        Assert.False(await service.VerifyAsync(user, delivery.Code, CancellationToken.None));
    }

    [Fact]
    public async Task FailedDeliveryInvalidatesThePersistedCode()
    {
        var (db, user, service, delivery, clock) = await CreateService();
        delivery.FailSend = true;

        await Assert.ThrowsAsync<EmailDeliveryException>(
            () => service.SendAsync(user, CancellationToken.None));

        var challenge = await db.MfaEmailOtpChallenges.SingleAsync();
        Assert.True(challenge.ExpiresAt <= clock.GetUtcNow());
        Assert.False(await service.VerifyAsync(user, delivery.Code, CancellationToken.None));
    }

    private static async Task<(
        CredoraDbContext Db,
        CredoraUser User,
        MfaEmailOtpService Service,
        TestEmailDelivery Delivery,
        ManualTimeProvider Clock)> CreateService()
    {
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var organizationContext = new TestOrganizationContext();
        var db = new CredoraDbContext(
            options,
            organizationContext,
            organizationContext,
            new EphemeralDataProtectionProvider());
        var user = new CredoraUser
        {
            Id = Guid.NewGuid(),
            Email = "staff@credora.test",
            UserName = "staff@credora.test",
            EmailConfirmed = true
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var settings = new JwtTokenSettings(
            "Credora.Tests",
            "Credora.Tests.Staff",
            RandomNumberGenerator.GetBytes(64),
            AccessTokenMinutes: 15,
            RefreshTokenDays: 30);
        var delivery = new TestEmailDelivery();
        var clock = new ManualTimeProvider(DateTimeOffset.Parse("2026-12-10T00:00:00Z"));
        var service = new MfaEmailOtpService(
            db,
            delivery,
            new MfaEmailOtpCodeHasher(settings),
            clock);

        return (db, user, service, delivery, clock);
    }

    private sealed class TestEmailDelivery : IEmailDelivery
    {
        public bool IsConfigured => true;
        public string Code { get; private set; } = string.Empty;
        public int SendCount { get; private set; }
        public bool FailSend { get; set; }

        public Task SendOrganizationInvitationAsync(
            string recipient,
            string displayName,
            string organizationName,
            string roleName,
            Uri invitationUri,
            DateTimeOffset expiresAt,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task SendLoginCodeAsync(
            string recipient,
            string code,
            DateTimeOffset expiresAt,
            CancellationToken cancellationToken)
        {
            Code = code;
            SendCount++;
            if (FailSend)
            {
                throw new EmailDeliveryException("Test delivery failure.", new InvalidOperationException());
            }
            return Task.CompletedTask;
        }

        public Task<string?> SendNotificationAsync(
            string recipient,
            string subject,
            string body,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class ManualTimeProvider(DateTimeOffset now) : TimeProvider
    {
        private DateTimeOffset currentTime = now;
        public override DateTimeOffset GetUtcNow() => currentTime;
        public void Advance(TimeSpan duration) => currentTime = currentTime.Add(duration);
    }

    private sealed class TestOrganizationContext : IOrganizationContext, ICurrentActorContext
    {
        public Guid? OrganizationId => null;
        public bool HasOrganization => false;
        public Guid? UserId => null;
    }
}
