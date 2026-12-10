using System.Security.Cryptography;
using Credora.Api.Auth;

namespace Credora.Tests;

public sealed class MfaEmailOtpCodeHasherTests
{
    [Fact]
    public void HashIsProtectedByServerKeyAndBoundToTheUser()
    {
        var settings = new JwtTokenSettings(
            "Credora.Tests",
            "Credora.Tests.Staff",
            RandomNumberGenerator.GetBytes(64),
            AccessTokenMinutes: 15,
            RefreshTokenDays: 30);
        var hasher = new MfaEmailOtpCodeHasher(settings);
        var userId = Guid.NewGuid();

        var hash = hasher.Hash(userId, "123456");

        Assert.NotEqual("123456", hash);
        Assert.True(hasher.Verify(userId, "123456", hash));
        Assert.False(hasher.Verify(Guid.NewGuid(), "123456", hash));
        Assert.False(hasher.Verify(userId, "654321", hash));
        Assert.False(hasher.Verify(userId, "123456", "invalid"));
    }
}
