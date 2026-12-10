using System.Globalization;
using System.Security.Cryptography;
using Credora.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Credora.Tests;

public sealed class AuthenticatorTotpTests
{
    [Fact]
    public async Task IdentityAuthenticatorProviderAcceptsGoogleAuthenticatorTotpCode()
    {
        const string sharedKey = "JBSWY3DPEHPK3PXP";
        var user = new CredoraUser { Id = Guid.NewGuid(), Email = "staff@credora.test" };
        var store = new AuthenticatorKeyStore(sharedKey);
        var userManager = new UserManager<CredoraUser>(
            store,
            Options.Create(new IdentityOptions()),
            new PasswordHasher<CredoraUser>(),
            Array.Empty<IUserValidator<CredoraUser>>(),
            Array.Empty<IPasswordValidator<CredoraUser>>(),
            new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            new ServiceCollection().BuildServiceProvider(),
            NullLogger<UserManager<CredoraUser>>.Instance);
        var provider = new AuthenticatorTokenProvider<CredoraUser>();
        var code = CreateTotp(sharedKey, DateTimeOffset.UtcNow);

        Assert.True(await provider.ValidateAsync(
            TokenOptions.DefaultAuthenticatorProvider,
            code,
            userManager,
            user));
    }

    private static string CreateTotp(string base32Secret, DateTimeOffset time)
    {
        var key = DecodeBase32(base32Secret);
        var timestep = BitConverter.GetBytes(time.ToUnixTimeSeconds() / 30);
        if (BitConverter.IsLittleEndian) Array.Reverse(timestep);

        using var hmac = new HMACSHA1(key);
        var hash = hmac.ComputeHash(timestep);
        var offset = hash[^1] & 0x0f;
        var binary = ((hash[offset] & 0x7f) << 24) |
            ((hash[offset + 1] & 0xff) << 16) |
            ((hash[offset + 2] & 0xff) << 8) |
            (hash[offset + 3] & 0xff);
        return (binary % 1_000_000).ToString("D6", CultureInfo.InvariantCulture);
    }

    private static byte[] DecodeBase32(string value)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var output = new List<byte>();
        var buffer = 0;
        var bits = 0;

        foreach (var character in value)
        {
            buffer = (buffer << 5) | alphabet.IndexOf(character);
            bits += 5;
            if (bits < 8) continue;
            bits -= 8;
            output.Add((byte)(buffer >> bits));
            buffer &= (1 << bits) - 1;
        }

        return output.ToArray();
    }

    private sealed class AuthenticatorKeyStore(string sharedKey) : IUserAuthenticatorKeyStore<CredoraUser>
    {
        public void Dispose()
        {
        }

        public Task<string?> GetAuthenticatorKeyAsync(CredoraUser user, CancellationToken cancellationToken = default) =>
            Task.FromResult<string?>(sharedKey);

        public Task SetAuthenticatorKeyAsync(CredoraUser user, string? key, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task<IdentityResult> CreateAsync(CredoraUser user, CancellationToken cancellationToken) =>
            Task.FromResult(IdentityResult.Success);

        public Task<IdentityResult> UpdateAsync(CredoraUser user, CancellationToken cancellationToken) =>
            Task.FromResult(IdentityResult.Success);

        public Task<IdentityResult> DeleteAsync(CredoraUser user, CancellationToken cancellationToken) =>
            Task.FromResult(IdentityResult.Success);

        public Task<CredoraUser?> FindByIdAsync(string userId, CancellationToken cancellationToken) =>
            Task.FromResult<CredoraUser?>(null);

        public Task<CredoraUser?> FindByNameAsync(string normalizedUserName, CancellationToken cancellationToken) =>
            Task.FromResult<CredoraUser?>(null);

        public Task<string?> GetNormalizedUserNameAsync(CredoraUser user, CancellationToken cancellationToken) =>
            Task.FromResult<string?>(user.NormalizedUserName);

        public Task<string> GetUserIdAsync(CredoraUser user, CancellationToken cancellationToken) =>
            Task.FromResult(user.Id.ToString());

        public Task<string?> GetUserNameAsync(CredoraUser user, CancellationToken cancellationToken) =>
            Task.FromResult<string?>(user.UserName);

        public Task SetNormalizedUserNameAsync(
            CredoraUser user,
            string? normalizedName,
            CancellationToken cancellationToken) => Task.CompletedTask;

        public Task SetUserNameAsync(CredoraUser user, string? userName, CancellationToken cancellationToken) =>
            Task.CompletedTask;
    }
}
