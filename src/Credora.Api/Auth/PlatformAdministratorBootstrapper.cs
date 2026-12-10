using Credora.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Credora.Api.Auth;

public static class PlatformAdministratorBootstrapper
{
    public static async Task InitializeAsync(
        IServiceProvider services,
        IConfiguration configuration,
        ILogger logger)
    {
        var email = configuration["Bootstrap:PlatformAdministrator:Email"]?.Trim();
        var password = configuration["Bootstrap:PlatformAdministrator:Password"];
        if (string.IsNullOrEmpty(email) && string.IsNullOrEmpty(password)) return;
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            throw new InvalidOperationException(
                "Both bootstrap platform administrator email and password must be configured together.");
        }

        await using var scope = services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<CredoraUser>>();
        if (await users.Users.AnyAsync(x => x.IsPlatformAdministrator)) return;

        if (await users.FindByEmailAsync(email) is not null)
        {
            throw new InvalidOperationException(
                "The configured bootstrap email already belongs to a non-platform administrator account.");
        }

        var user = new CredoraUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            DisplayName = "Platform Administrator",
            IsPlatformAdministrator = true,
            IsActive = true
        };
        var result = await users.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            var errorCodes = string.Join(", ", result.Errors.Select(x => x.Code));
            throw new InvalidOperationException(
                $"Could not create bootstrap platform administrator. Identity errors: {errorCodes}");
        }

        logger.LogInformation("Created the configured bootstrap platform administrator account.");
    }
}
