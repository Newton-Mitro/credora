using Credora.Api.Contracts;
using Credora.Api.Documents;
using Credora.Api.Email;
using Credora.Api.Profiles;
using Credora.Infrastructure.Data;
using Credora.Infrastructure.Identity;
using Credora.Infrastructure.Organization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Credora.Api.Controllers;

[ApiController]
[Route("api/v1/auth/profile")]
public sealed class AccountProfileController(
    UserManager<CredoraUser> users,
    CredoraDbContext db,
    IProfilePhotoStorage photoStorage,
    IDocumentMalwareScanner malwareScanner,
    IEmailDelivery emailDelivery,
    IOptions<SmtpEmailOptions> emailOptions,
    RequestOrganizationContext requestContext,
    IWebHostEnvironment environment,
    ILogger<AccountProfileController> logger) : ControllerBase
{
    private const long MaximumPhotoSizeBytes = 3 * 1024 * 1024;
    private const int MaximumUploadRequestBytes = 4 * 1024 * 1024;
    private const string RefreshCookieName = "credora_refresh";

    [HttpPut]
    [Authorize]
    public async Task<IActionResult> UpdateProfile(
        UpdateAccountProfileRequest request,
        CancellationToken cancellationToken)
    {
        if (User.HasClaim("member_portal", "true")) return Forbid();
        var user = await GetActiveUserAsync();
        if (user is null) return Unauthorized();

        var displayName = request.DisplayName.Trim();
        if (displayName.Length is < 2 or > 100)
        {
            return BadRequest("Name must contain between 2 and 100 characters.");
        }

        user.DisplayName = displayName;
        var result = await users.UpdateAsync(user);
        if (!result.Succeeded)
        {
            return BadRequest(result.Errors.Select(error => error.Description).ToArray());
        }

        return NoContent();
    }

    [HttpGet("photo")]
    [Authorize]
    public async Task<IActionResult> GetProfilePhoto(CancellationToken cancellationToken)
    {
        if (User.HasClaim("member_portal", "true")) return Forbid();
        var user = await GetActiveUserAsync();
        if (user is null) return Unauthorized();
        if (user.ProfilePhotoId is not Guid photoId || user.ProfilePhotoContentType is not string contentType)
        {
            return NoContent();
        }

        try
        {
            var stream = await photoStorage.OpenReadAsync(user.Id, photoId, cancellationToken);
            Response.Headers["Cache-Control"] = "private, no-store";
            Response.Headers["X-Content-Type-Options"] = "nosniff";
            return File(stream, contentType);
        }
        catch (FileNotFoundException)
        {
            return NotFound();
        }
        catch (IOException exception)
        {
            logger.LogError(exception, "Could not read profile photo for user {UserId}.", user.Id);
            return StatusCode(StatusCodes.Status500InternalServerError, "The profile photo could not be loaded.");
        }
        catch (UnauthorizedAccessException exception)
        {
            logger.LogError(exception, "Could not access profile photo for user {UserId}.", user.Id);
            return StatusCode(StatusCodes.Status500InternalServerError, "The profile photo could not be loaded.");
        }
    }

    [HttpPost("photo")]
    [Authorize]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaximumUploadRequestBytes)]
    public async Task<IActionResult> UploadProfilePhoto(
        [FromForm] UploadAccountProfilePhoto request,
        CancellationToken cancellationToken)
    {
        if (User.HasClaim("member_portal", "true")) return Forbid();
        var user = await GetActiveUserAsync();
        if (user is null) return Unauthorized();

        var photo = request.Photo;
        if (photo.Length == 0) return BadRequest("The profile photo is empty.");
        if (photo.Length > MaximumPhotoSizeBytes)
        {
            return StatusCode(StatusCodes.Status413PayloadTooLarge, "Profile photos may not exceed 3 MiB.");
        }

        await using var uploadedContent = photo.OpenReadStream();
        using var content = new MemoryStream(checked((int)photo.Length));
        await uploadedContent.CopyToAsync(content, cancellationToken);
        if (content.Length != photo.Length)
        {
            return BadRequest("The profile photo could not be read completely.");
        }
        if (content.Length > MaximumPhotoSizeBytes)
        {
            return StatusCode(StatusCodes.Status413PayloadTooLarge, "Profile photos may not exceed 3 MiB.");
        }

        var contentType = DetectImageContentType(content.GetBuffer().AsSpan(0, checked((int)content.Length)));
        if (contentType is null)
        {
            return StatusCode(StatusCodes.Status415UnsupportedMediaType, "Choose a JPEG or PNG image.");
        }

        content.Position = 0;
        MalwareScanResult scanResult;
        try
        {
            scanResult = await malwareScanner.ScanAsync(content, cancellationToken);
        }
        catch (MalwareScannerUnavailableException exception)
        {
            logger.LogError(exception, "Malware scanning is unavailable; profile photo upload was rejected.");
            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                "Photo scanning is temporarily unavailable. No photo was stored.");
        }

        if (scanResult == MalwareScanResult.Infected)
        {
            return UnprocessableEntity("The profile photo failed the malware scan.");
        }
        if (scanResult != MalwareScanResult.Clean)
        {
            logger.LogError("Malware scanner returned an unknown result; profile photo upload was rejected.");
            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                "Photo scanning is temporarily unavailable. No photo was stored.");
        }

        var photoId = Guid.NewGuid();
        content.Position = 0;
        try
        {
            await photoStorage.StoreAsync(user.Id, photoId, content, cancellationToken);
        }
        catch (IOException exception)
        {
            logger.LogError(exception, "Could not store profile photo for user {UserId}.", user.Id);
            return StatusCode(StatusCodes.Status500InternalServerError, "The profile photo could not be stored.");
        }
        catch (UnauthorizedAccessException exception)
        {
            logger.LogError(exception, "Could not access private profile photo storage for user {UserId}.", user.Id);
            return StatusCode(StatusCodes.Status500InternalServerError, "The profile photo could not be stored.");
        }

        var previousPhotoId = user.ProfilePhotoId;
        user.ProfilePhotoId = photoId;
        user.ProfilePhotoContentType = contentType;
        IdentityResult updateResult;
        try
        {
            updateResult = await users.UpdateAsync(user);
        }
        catch (DbUpdateException exception)
        {
            logger.LogError(exception, "Could not save profile photo metadata for user {UserId}.", user.Id);
            await TryDeletePhotoAsync(user.Id, photoId);
            return StatusCode(StatusCodes.Status500InternalServerError, "The profile photo could not be registered.");
        }

        if (!updateResult.Succeeded)
        {
            await TryDeletePhotoAsync(user.Id, photoId);
            return BadRequest(updateResult.Errors.Select(error => error.Description).ToArray());
        }

        if (previousPhotoId is Guid oldPhotoId) await TryDeletePhotoAsync(user.Id, oldPhotoId);
        return NoContent();
    }

    [HttpDelete("photo")]
    [Authorize]
    public async Task<IActionResult> DeleteProfilePhoto(CancellationToken cancellationToken)
    {
        if (User.HasClaim("member_portal", "true")) return Forbid();
        var user = await GetActiveUserAsync();
        if (user is null) return Unauthorized();
        if (user.ProfilePhotoId is not Guid photoId) return NoContent();

        user.ProfilePhotoId = null;
        user.ProfilePhotoContentType = null;
        var result = await users.UpdateAsync(user);
        if (!result.Succeeded)
        {
            return BadRequest(result.Errors.Select(error => error.Description).ToArray());
        }

        await TryDeletePhotoAsync(user.Id, photoId);
        return NoContent();
    }

    [HttpPost("email-change")]
    [Authorize]
    public async Task<IActionResult> RequestEmailChange(
        RequestAccountEmailChange request,
        CancellationToken cancellationToken)
    {
        if (User.HasClaim("member_portal", "true")) return Forbid();
        var user = await GetActiveUserAsync();
        if (user is null) return Unauthorized();
        if (IsLocked(user))
        {
            return StatusCode(StatusCodes.Status423Locked, "The account is temporarily locked.");
        }
        if (!await users.CheckPasswordAsync(user, request.CurrentPassword))
        {
            EnsureSucceeded(await users.AccessFailedAsync(user));
            return BadRequest("Current password is incorrect.");
        }

        EnsureSucceeded(await users.ResetAccessFailedCountAsync(user));
        var newEmail = request.Email.Trim();
        if (string.Equals(user.Email, newEmail, StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest("Choose an email address different from the current one.");
        }
        var existingUser = await users.FindByEmailAsync(newEmail);
        if (existingUser is not null && existingUser.Id != user.Id)
        {
            return Conflict("That email address is already associated with an account.");
        }
        if (!emailDelivery.IsConfigured)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, "Email delivery is not configured.");
        }

        EnsureSucceeded(await users.UpdateSecurityStampAsync(user));
        var token = await users.GenerateChangeEmailTokenAsync(user, newEmail);
        var query = QueryString.Create(new Dictionary<string, string?>
        {
            ["userId"] = user.Id.ToString("D"),
            ["email"] = newEmail,
            ["token"] = token
        });
        var verificationUri = new Uri(
            $"{emailOptions.Value.VerificationBaseUrl.TrimEnd('/')}/confirm-email-change{query}");

        try
        {
            await emailDelivery.SendNotificationAsync(
                newEmail,
                "Verify your new Credora email address",
                $"Confirm your email address by opening this link:\n\n{verificationUri}\n\nIf you did not request this change, ignore this message.",
                cancellationToken);
        }
        catch (EmailDeliveryException exception)
        {
            logger.LogError(exception, "Could not deliver email-change verification for user {UserId}.", user.Id);
            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                "The verification email could not be delivered. Your email address has not changed.");
        }

        return Accepted(new { message = "Check your new email address to verify the change." });
    }

    [HttpPost("email-change/confirm")]
    [AllowAnonymous]
    public async Task<IActionResult> ConfirmEmailChange(
        ConfirmAccountEmailChange request,
        CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(request.UserId.ToString());
        if (user is null || !user.IsActive)
        {
            return BadRequest("The email verification link is invalid or expired.");
        }

        await using var transaction = db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(cancellationToken)
            : null;
        requestContext.SetActor(user.Id);
        var result = await users.ChangeEmailAsync(user, request.Email.Trim(), request.Token);
        if (!result.Succeeded)
        {
            if (transaction is not null) await transaction.RollbackAsync(cancellationToken);
            if (result.Errors.Any(error => error.Code == "DuplicateEmail"))
            {
                return Conflict("That email address is already associated with an account.");
            }

            return BadRequest("The email verification link is invalid or expired.");
        }

        EnsureSucceeded(await users.UpdateSecurityStampAsync(user));
        var refreshTokens = await db.RefreshTokens
            .Where(token => token.UserId == user.Id && token.RevokedAt == null)
            .ToListAsync(cancellationToken);
        var now = DateTimeOffset.UtcNow;
        foreach (var refreshToken in refreshTokens)
        {
            refreshToken.RevokedAt = now;
            refreshToken.Version++;
        }
        if (refreshTokens.Count > 0) await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null) await transaction.CommitAsync(cancellationToken);

        Response.Cookies.Delete(RefreshCookieName, new CookieOptions
        {
            HttpOnly = true,
            Secure = !environment.IsDevelopment(),
            SameSite = SameSiteMode.Strict,
            Path = "/api/v1/auth"
        });
        return NoContent();
    }

    private async Task<CredoraUser?> GetActiveUserAsync()
    {
        if (!Guid.TryParse(User.FindFirst("sub")?.Value, out var userId)) return null;
        var user = await users.FindByIdAsync(userId.ToString());
        return user is { IsActive: true, EmailConfirmed: true } ? user : null;
    }

    private async Task TryDeletePhotoAsync(Guid userId, Guid photoId)
    {
        try
        {
            await photoStorage.DeleteAsync(userId, photoId, CancellationToken.None);
        }
        catch (IOException exception)
        {
            logger.LogCritical(exception, "Could not remove profile photo {PhotoId} for user {UserId}.", photoId, userId);
        }
        catch (UnauthorizedAccessException exception)
        {
            logger.LogCritical(exception, "Could not remove profile photo {PhotoId} for user {UserId}.", photoId, userId);
        }
    }

    private static string? DetectImageContentType(ReadOnlySpan<byte> content)
    {
        if (content.Length >= 3 && content[0] == 0xff && content[1] == 0xd8 && content[2] == 0xff)
        {
            return "image/jpeg";
        }
        if (content.Length >= 8 &&
            content[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a }))
        {
            return "image/png";
        }

        return null;
    }

    private static bool IsLocked(CredoraUser user) =>
        user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTimeOffset.UtcNow;

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded) throw new InvalidOperationException(string.Join("; ", result.Errors.Select(error => error.Code)));
    }
}
