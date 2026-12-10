using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using Credora.Api.Auth;
using Credora.Infrastructure.Identity;
using Microsoft.IdentityModel.Tokens;

namespace Credora.Tests;

public sealed class JwtTokenIssuerTests
{
    [Fact]
    public void Issue_CreatesSignedTokenAndHashedRefreshToken()
    {
        var settings = new JwtTokenSettings(
            "Credora.Tests",
            "Credora.Tests.Staff",
            RandomNumberGenerator.GetBytes(64),
            AccessTokenMinutes: 15,
            RefreshTokenDays: 30);
        var user = new CredoraUser
        {
            Id = Guid.NewGuid(),
            Email = "staff@example.test",
            IsPlatformAdministrator = true
        };
        var issuer = new JwtTokenIssuer(settings);

        var issued = issuer.Issue(user);
        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
        var principal = handler.ValidateToken(
            issued.AccessToken,
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = settings.Issuer,
                ValidateAudience = true,
                ValidAudience = settings.Audience,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(settings.SigningKey),
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(30)
            },
            out _);

        Assert.Equal(user.Id.ToString(), principal.FindFirst("sub")?.Value);
        Assert.Equal("true", principal.FindFirst("platform_admin")?.Value);
        Assert.Equal("pwd", principal.FindFirst("amr")?.Value);
        Assert.NotEqual(issued.RefreshToken, issued.RefreshTokenHash);
        Assert.Equal(issued.RefreshTokenHash, JwtTokenIssuer.HashRefreshToken(issued.RefreshToken));
        Assert.Equal(64, issued.RefreshTokenHash.Length);
    }

    [Fact]
    public void Issue_RefreshKeepsTheOriginalFamily()
    {
        var issuer = new JwtTokenIssuer(new JwtTokenSettings(
            "Credora.Tests",
            "Credora.Tests.Staff",
            RandomNumberGenerator.GetBytes(64),
            AccessTokenMinutes: 15,
            RefreshTokenDays: 30));
        var familyId = Guid.NewGuid();

        var issued = issuer.Issue(new CredoraUser { Id = Guid.NewGuid() }, familyId);

        Assert.Equal(familyId, issued.FamilyId);
    }

    [Fact]
    public void Issue_IdentifiesAuthenticatorVerifiedSessions()
    {
        var issuer = new JwtTokenIssuer(new JwtTokenSettings(
            "Credora.Tests",
            "Credora.Tests.Staff",
            RandomNumberGenerator.GetBytes(64),
            AccessTokenMinutes: 15,
            RefreshTokenDays: 30));

        var issued = issuer.Issue(new CredoraUser
        {
            Id = Guid.NewGuid(),
            TwoFactorEnabled = true
        });
        var token = new JwtSecurityTokenHandler().ReadJwtToken(issued.AccessToken);

        Assert.Equal("mfa", token.Claims.Single(claim => claim.Type == "amr").Value);
    }

    [Fact]
    public void Issue_PreservesEmailOtpAsTheAuthenticationMethod()
    {
        var issuer = new JwtTokenIssuer(new JwtTokenSettings(
            "Credora.Tests",
            "Credora.Tests.Staff",
            RandomNumberGenerator.GetBytes(64),
            AccessTokenMinutes: 15,
            RefreshTokenDays: 30));
        var user = new CredoraUser { Id = Guid.NewGuid(), TwoFactorEnabled = true };

        var first = issuer.Issue(user, authenticationMethod: "email_otp");
        var refreshed = issuer.Issue(user, first.FamilyId, "email_otp");
        var handler = new JwtSecurityTokenHandler();

        Assert.Equal("email_otp", handler.ReadJwtToken(first.AccessToken).Claims.Single(x => x.Type == "amr").Value);
        Assert.Equal("email_otp", handler.ReadJwtToken(refreshed.AccessToken).Claims.Single(x => x.Type == "amr").Value);
    }
}
