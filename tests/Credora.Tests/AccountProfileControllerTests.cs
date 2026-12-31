using System.Security.Claims;
using System.Text;
using Credora.Api.Controllers;
using Credora.Api.Contracts;
using Credora.Api.Documents;
using Credora.Api.Email;
using Credora.Api.Profiles;
using Credora.Infrastructure.Data;
using Credora.Infrastructure.Identity;
using Credora.Infrastructure.Organization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.DependencyInjection;

namespace Credora.Tests;

public sealed class AccountProfileControllerTests
{
    [Fact]
    public async Task UpdateProfileChangesDisplayName()
    {
        var fixture = await CreateFixtureAsync();

        var result = await fixture.Controller.UpdateProfile(
            new UpdateAccountProfileRequest("Updated Staff Name"),
            CancellationToken.None);

        Assert.IsType<NoContentResult>(result);
        Assert.Equal("Updated Staff Name", fixture.User.DisplayName);
    }

    [Fact]
    public async Task EmailChangeRequiresVerificationBeforeChangingAccountEmail()
    {
        var fixture = await CreateFixtureAsync();

        var requestResult = await fixture.Controller.RequestEmailChange(
            new RequestAccountEmailChange("new-staff@example.test", CurrentPassword),
            CancellationToken.None);

        Assert.IsType<AcceptedResult>(requestResult);
        Assert.Equal("staff@example.test", fixture.User.Email);
        Assert.Equal("new-staff@example.test", fixture.EmailDelivery.Recipient);

        var link = fixture.EmailDelivery.Body!
            .Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Single(line => line.StartsWith("https://credora.test/confirm-email-change", StringComparison.Ordinal));
        var query = QueryHelpers.ParseQuery(new Uri(link).Query);
        var confirmation = await fixture.Controller.ConfirmEmailChange(
            new ConfirmAccountEmailChange(
                Guid.Parse(query["userId"]!),
                query["email"]!,
                query["token"]!),
            CancellationToken.None);

        Assert.IsType<NoContentResult>(confirmation);
        Assert.Equal("new-staff@example.test", fixture.User.Email);
        Assert.True(fixture.User.EmailConfirmed);
    }

    [Fact]
    public async Task ProfilePhotoUploadStoresOnlyRecognizedImageContent()
    {
        var fixture = await CreateFixtureAsync();
        var image = new FormFile(
            new MemoryStream([0xff, 0xd8, 0xff, 0xd9]),
            0,
            4,
            "Photo",
            "staff.jpg");

        var result = await fixture.Controller.UploadProfilePhoto(
            new UploadAccountProfilePhoto(image),
            CancellationToken.None);

        Assert.IsType<NoContentResult>(result);
        Assert.NotNull(fixture.User.ProfilePhotoId);
        Assert.Equal("image/jpeg", fixture.User.ProfilePhotoContentType);
        Assert.Contains(
            (fixture.User.Id, fixture.User.ProfilePhotoId.Value),
            fixture.PhotoStorage.Photos.Keys);
    }

    [Fact]
    public async Task GetProfilePhotoReturnsNoContentWhenPhotoIsNotSet()
    {
        var fixture = await CreateFixtureAsync();

        var result = await fixture.Controller.GetProfilePhoto(CancellationToken.None);

        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task ProfilePhotoUploadRejectsUnrecognizedImageContent()
    {
        var fixture = await CreateFixtureAsync();
        var image = new FormFile(
            new MemoryStream(Encoding.UTF8.GetBytes("not an image")),
            0,
            12,
            "Photo",
            "staff.jpg");

        var result = await fixture.Controller.UploadProfilePhoto(
            new UploadAccountProfilePhoto(image),
            CancellationToken.None);

        Assert.Equal(StatusCodes.Status415UnsupportedMediaType, Assert.IsType<ObjectResult>(result).StatusCode);
        Assert.Empty(fixture.PhotoStorage.Photos);
    }

    private const string CurrentPassword = "OldPassword123!";

    private static async Task<Fixture> CreateFixtureAsync()
    {
        var requestContext = new RequestOrganizationContext();
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var dataProtectionProvider = new EphemeralDataProtectionProvider();
        var db = new CredoraDbContext(options, requestContext, requestContext, dataProtectionProvider);
        var identityOptions = new IdentityOptions();
        identityOptions.Password.RequiredLength = 12;
        identityOptions.Password.RequireDigit = true;
        identityOptions.Password.RequireLowercase = true;
        identityOptions.Password.RequireUppercase = true;
        identityOptions.Password.RequireNonAlphanumeric = true;
        identityOptions.Tokens.ChangeEmailTokenProvider = TokenOptions.DefaultProvider;
        identityOptions.Tokens.ProviderMap[TokenOptions.DefaultProvider] =
            new TokenProviderDescriptor(typeof(TestEmailChangeTokenProvider));

        var services = new ServiceCollection()
            .AddSingleton<TestEmailChangeTokenProvider>()
            .BuildServiceProvider();
        var users = new UserManager<CredoraUser>(
            new UserStore<CredoraUser, IdentityRole<Guid>, CredoraDbContext, Guid>(db),
            Options.Create(identityOptions),
            new PasswordHasher<CredoraUser>(),
            [new UserValidator<CredoraUser>()],
            [new PasswordValidator<CredoraUser>()],
            new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            services,
            NullLogger<UserManager<CredoraUser>>.Instance);
        var user = new CredoraUser
        {
            Id = Guid.NewGuid(),
            UserName = "staff@example.test",
            Email = "staff@example.test",
            DisplayName = "Test Staff",
            IsActive = true,
            EmailConfirmed = true
        };
        Assert.True((await users.CreateAsync(user, CurrentPassword)).Succeeded);

        var emailDelivery = new TestEmailDelivery();
        var photoStorage = new TestProfilePhotoStorage();
        var controller = new AccountProfileController(
            users,
            db,
            photoStorage,
            new CleanMalwareScanner(),
            emailDelivery,
            Options.Create(new SmtpEmailOptions
            {
                VerificationBaseUrl = "https://credora.test"
            }),
            requestContext,
            new TestWebHostEnvironment(),
            NullLogger<AccountProfileController>.Instance)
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

        return new Fixture(controller, db, users, user, emailDelivery, photoStorage);
    }

    private sealed record Fixture(
        AccountProfileController Controller,
        CredoraDbContext Db,
        UserManager<CredoraUser> Users,
        CredoraUser User,
        TestEmailDelivery EmailDelivery,
        TestProfilePhotoStorage PhotoStorage);

    private sealed class TestEmailDelivery : IEmailDelivery
    {
        public bool IsConfigured => true;
        public string? Recipient { get; private set; }
        public string? Body { get; private set; }

        public Task SendOrganizationInvitationAsync(
            string recipient,
            string displayName,
            string organizationName,
            string roleName,
            Uri invitationUri,
            DateTimeOffset expiresAt,
            CancellationToken cancellationToken) => Task.CompletedTask;

        public Task SendLoginCodeAsync(
            string recipient,
            string code,
            DateTimeOffset expiresAt,
            CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<string?> SendNotificationAsync(
            string recipient,
            string subject,
            string body,
            CancellationToken cancellationToken)
        {
            Recipient = recipient;
            Body = body;
            return Task.FromResult<string?>(null);
        }
    }

    private sealed class TestProfilePhotoStorage : IProfilePhotoStorage
    {
        public Dictionary<(Guid UserId, Guid PhotoId), byte[]> Photos { get; } = [];

        public async Task StoreAsync(Guid userId, Guid photoId, Stream content, CancellationToken cancellationToken)
        {
            using var memory = new MemoryStream();
            await content.CopyToAsync(memory, cancellationToken);
            Photos[(userId, photoId)] = memory.ToArray();
        }

        public Task<Stream> OpenReadAsync(Guid userId, Guid photoId, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Stream content = new MemoryStream(Photos[(userId, photoId)]);
            return Task.FromResult(content);
        }

        public Task DeleteAsync(Guid userId, Guid photoId, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Photos.Remove((userId, photoId));
            return Task.CompletedTask;
        }
    }

    private sealed class CleanMalwareScanner : IDocumentMalwareScanner
    {
        public Task<MalwareScanResult> ScanAsync(Stream content, CancellationToken cancellationToken) =>
            Task.FromResult(MalwareScanResult.Clean);
    }

    private sealed class TestEmailChangeTokenProvider : IUserTwoFactorTokenProvider<CredoraUser>
    {
        public string Name => TokenOptions.DefaultProvider;

        public Task<bool> CanGenerateTwoFactorTokenAsync(
            UserManager<CredoraUser> manager,
            CredoraUser user) => Task.FromResult(true);

        public Task<string> GenerateAsync(
            string purpose,
            UserManager<CredoraUser> manager,
            CredoraUser user) => Task.FromResult(purpose);

        public Task<bool> ValidateAsync(
            string purpose,
            string token,
            UserManager<CredoraUser> manager,
            CredoraUser user) => Task.FromResult(string.Equals(purpose, token, StringComparison.Ordinal));
    }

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
