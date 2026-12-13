using System.Security.Claims;
using Credora.Api.Contracts;
using Credora.Api.Controllers;
using Credora.Infrastructure.Data;
using Credora.Infrastructure.Identity;
using Credora.Infrastructure.Organization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Credora.Tests;

public sealed class ChangePasswordTests
{
    [Fact]
    public async Task ChangePasswordUpdatesPasswordRevokesSessionsAndClearsRefreshCookies()
    {
        var fixture = await CreateFixture();

        var result = await fixture.Controller.ChangePassword(
            new ChangePasswordRequest(CurrentPassword, "BrandNewPassword456!"),
            CancellationToken.None);

        Assert.IsType<NoContentResult>(result);
        Assert.False(await fixture.Users.CheckPasswordAsync(fixture.User, CurrentPassword));
        Assert.True(await fixture.Users.CheckPasswordAsync(fixture.User, "BrandNewPassword456!"));
        var token = await fixture.Db.RefreshTokens.SingleAsync();
        Assert.NotNull(token.RevokedAt);
        Assert.Equal(1, token.Version);
        Assert.Contains("credora_refresh", fixture.Controller.Response.Headers.SetCookie.ToString());
    }

    [Fact]
    public async Task IncorrectCurrentPasswordReturnsBadRequestAndRecordsFailure()
    {
        var fixture = await CreateFixture();

        var result = await fixture.Controller.ChangePassword(
            new ChangePasswordRequest("WrongPassword123!", "BrandNewPassword456!"),
            CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal("Current password is incorrect.", badRequest.Value);
        Assert.Equal(1, fixture.User.AccessFailedCount);
        Assert.True(await fixture.Users.CheckPasswordAsync(fixture.User, CurrentPassword));
        Assert.Null((await fixture.Db.RefreshTokens.SingleAsync()).RevokedAt);
    }

    [Fact]
    public async Task PasswordPolicyErrorsDoNotChangePasswordOrRevokeSessions()
    {
        var fixture = await CreateFixture();

        var result = await fixture.Controller.ChangePassword(
            new ChangePasswordRequest(CurrentPassword, "weakpasswordonly"),
            CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result);
        Assert.True(await fixture.Users.CheckPasswordAsync(fixture.User, CurrentPassword));
        Assert.Null((await fixture.Db.RefreshTokens.SingleAsync()).RevokedAt);
    }

    private const string CurrentPassword = "OldPassword123!";

    private static async Task<Fixture> CreateFixture()
    {
        var requestContext = new RequestOrganizationContext();
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new CredoraDbContext(options, requestContext, requestContext, new EphemeralDataProtectionProvider());
        var identityOptions = new IdentityOptions();
        identityOptions.Password.RequiredLength = 12;
        identityOptions.Password.RequireDigit = true;
        identityOptions.Password.RequireLowercase = true;
        identityOptions.Password.RequireUppercase = true;
        identityOptions.Password.RequireNonAlphanumeric = true;
        identityOptions.Lockout.AllowedForNewUsers = true;

        var users = new UserManager<CredoraUser>(
            new UserStore<CredoraUser, IdentityRole<Guid>, CredoraDbContext, Guid>(db),
            Options.Create(identityOptions),
            new PasswordHasher<CredoraUser>(),
            [new UserValidator<CredoraUser>()],
            [new PasswordValidator<CredoraUser>()],
            new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            new ServiceCollection().BuildServiceProvider(),
            NullLogger<UserManager<CredoraUser>>.Instance);
        var user = new CredoraUser
        {
            Id = Guid.NewGuid(),
            UserName = "staff@example.test",
            Email = "staff@example.test",
            DisplayName = "Test Staff",
            IsActive = true,
            IsPlatformAdministrator = true,
            EmailConfirmed = true
        };
        Assert.True((await users.CreateAsync(user, CurrentPassword)).Succeeded);

        db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            User = user,
            FamilyId = Guid.NewGuid(),
            TokenHash = new string('a', 64),
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(1)
        });
        await db.SaveChangesAsync();

        var controller = new AuthenticationController(
            users,
            db,
            null!,
            null!,
            null!,
            requestContext,
            new TestWebHostEnvironment(),
            NullLogger<AuthenticationController>.Instance)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(
                        [new Claim("sub", user.Id.ToString())],
                        "test"))
                }
            }
        };

        return new Fixture(controller, users, db, user);
    }

    private sealed record Fixture(
        AuthenticationController Controller,
        UserManager<CredoraUser> Users,
        CredoraDbContext Db,
        CredoraUser User);

    private sealed class TestWebHostEnvironment : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "Credora.Tests";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = string.Empty;
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ContentRootPath { get; set; } = string.Empty;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
