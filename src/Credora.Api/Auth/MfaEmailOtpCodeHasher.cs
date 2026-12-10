using System.Security.Cryptography;
using System.Text;

namespace Credora.Api.Auth;

public sealed class MfaEmailOtpCodeHasher
{
    private readonly byte[] key;

    public MfaEmailOtpCodeHasher(JwtTokenSettings settings)
    {
        key = HMACSHA256.HashData(
            settings.SigningKey,
            Encoding.UTF8.GetBytes("Credora.MfaEmailOtp.HashingKey.v1"));
    }

    public string Hash(Guid userId, string code)
    {
        var value = Encoding.UTF8.GetBytes($"{userId:D}:{code}");
        return Convert.ToHexString(HMACSHA256.HashData(key, value));
    }

    public bool Verify(Guid userId, string code, string expectedHash)
    {
        if (expectedHash.Length != 64 || expectedHash.Any(character => !Uri.IsHexDigit(character)))
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(
            Convert.FromHexString(Hash(userId, code)),
            Convert.FromHexString(expectedHash));
    }
}
