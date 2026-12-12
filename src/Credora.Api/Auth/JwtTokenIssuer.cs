using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Credora.Infrastructure.Identity;
using Microsoft.IdentityModel.Tokens;

namespace Credora.Api.Auth;

public sealed class JwtTokenIssuer(JwtTokenSettings settings)
{
    public TokenIssuance Issue(
        CredoraUser user,
        Guid? familyId = null,
        string? authenticationMethod = null,
        IReadOnlyDictionary<string, string>? additionalClaims = null)
    {
        var now = DateTimeOffset.UtcNow;
        var expiresAt = now.AddMinutes(settings.AccessTokenMinutes);
        var method = authenticationMethod ?? (user.TwoFactorEnabled ? "mfa" : "pwd");
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new("amr", method)
        };
        if (user.IsPlatformAdministrator)
        {
            claims.Add(new Claim("platform_admin", "true"));
        }
        if (additionalClaims is not null)
        {
            claims.AddRange(additionalClaims.Select(claim =>
                new Claim(claim.Key, claim.Value)));
        }

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(settings.SigningKey),
            SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: settings.Issuer,
            audience: settings.Audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: credentials);
        var refreshToken = Microsoft.AspNetCore.WebUtilities.WebEncoders.Base64UrlEncode(
            RandomNumberGenerator.GetBytes(64));
        var refreshExpiresAt = now.AddDays(settings.RefreshTokenDays);

        return new TokenIssuance(
            new JwtSecurityTokenHandler().WriteToken(token),
            refreshToken,
            HashRefreshToken(refreshToken),
            familyId ?? Guid.NewGuid(),
            expiresAt,
            refreshExpiresAt);
    }

    public static string HashRefreshToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}

public sealed record JwtTokenSettings(
    string Issuer,
    string Audience,
    byte[] SigningKey,
    int AccessTokenMinutes,
    int RefreshTokenDays);

public sealed record TokenIssuance(
    string AccessToken,
    string RefreshToken,
    string RefreshTokenHash,
    Guid FamilyId,
    DateTimeOffset AccessExpiresAt,
    DateTimeOffset RefreshExpiresAt);
