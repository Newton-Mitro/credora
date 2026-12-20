using Credora.Api.Auth;
using Credora.Api.Contracts;
using Credora.Api.Email;
using Credora.Application.Abstractions;
using Credora.Infrastructure.Data;
using Credora.Infrastructure.Identity;
using Credora.Infrastructure.Organization;
using Credora.Domain.Audit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Credora.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthenticationController(
    UserManager<CredoraUser> users,
    CredoraDbContext db,
    JwtTokenIssuer tokenIssuer,
    MfaEmailOtpService emailOtp,
    IEmailDelivery emailDelivery,
    RequestOrganizationContext requestContext,
    IWebHostEnvironment environment,
    ILogger<AuthenticationController> logger) : ControllerBase
{
    private const string RefreshCookieName = "credora_refresh";

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthenticationResponse>> Login(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        var user = await users.FindByEmailAsync(request.Email.Trim());
        if (user is null || !user.IsActive || !user.EmailConfirmed ||
            user.LockoutEnd > DateTimeOffset.UtcNow)
        {
            return Unauthorized();
        }

        if (!await users.CheckPasswordAsync(user, request.Password))
        {
            var failed = await users.AccessFailedAsync(user);
            EnsureSucceeded(failed);
            return Unauthorized();
        }

        var authenticationMethod = "pwd";
        if (user.TwoFactorEnabled)
        {
            var authenticatorCode = request.AuthenticatorCode?.Trim();
            var recoveryCode = request.RecoveryCode?.Trim();
            var emailOtpCode = request.EmailOtpCode?.Trim();
            var suppliedFactors = new[]
            {
                authenticatorCode,
                recoveryCode,
                emailOtpCode
            }.Count(code => !string.IsNullOrWhiteSpace(code));
            if (suppliedFactors > 1)
                return BadRequest("Provide only one second-factor code.");

            if (suppliedFactors == 0)
            {
                SetNoStoreHeaders();
                return Accepted(new LoginChallengeResponse(
                    RequiresTwoFactor: true,
                    EmailOtpAvailable: user.EmailOtpEnabled && emailDelivery.IsConfigured));
            }

            var validSecondFactor = !string.IsNullOrWhiteSpace(authenticatorCode)
                ? await VerifyAuthenticatorCodeAsync(user, authenticatorCode)
                : !string.IsNullOrWhiteSpace(recoveryCode)
                    ? (await users.RedeemTwoFactorRecoveryCodeAsync(user, recoveryCode)).Succeeded
                    : user.EmailOtpEnabled && await emailOtp.VerifyAsync(user, emailOtpCode!, cancellationToken);
            if (!validSecondFactor)
            {
                EnsureSucceeded(await users.AccessFailedAsync(user));
                return Unauthorized();
            }
            authenticationMethod = !string.IsNullOrWhiteSpace(emailOtpCode) ? "email_otp" : "mfa";
        }
        else if (!string.IsNullOrWhiteSpace(request.AuthenticatorCode) ||
                 !string.IsNullOrWhiteSpace(request.RecoveryCode) ||
                 !string.IsNullOrWhiteSpace(request.EmailOtpCode))
        {
            return BadRequest("Two-factor authentication is not enabled for this account.");
        }

        EnsureSucceeded(await users.ResetAccessFailedCountAsync(user));
        requestContext.SetActor(user.Id);
        var issuance = tokenIssuer.Issue(user, authenticationMethod: authenticationMethod);
        db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            FamilyId = issuance.FamilyId,
            TokenHash = issuance.RefreshTokenHash,
            AuthenticationMethod = authenticationMethod,
            ExpiresAt = issuance.RefreshExpiresAt
        });
        await db.SaveChangesAsync(cancellationToken);

        await AddLoginAuditEventsAsync(user, cancellationToken);

        SetNoStoreHeaders();
        SetRefreshCookie(issuance);
        return Ok(new AuthenticationResponse(issuance.AccessToken, "Bearer", issuance.AccessExpiresAt));
    }

    [HttpPost("/api/v1/member/auth/login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthenticationResponse>> MemberLogin(
        MemberLoginRequest request,
        CancellationToken cancellationToken)
    {
        var user = await users.FindByEmailAsync(request.Email.Trim());
        if (user is null || !user.IsActive || !user.EmailConfirmed ||
            user.LockoutEnd > DateTimeOffset.UtcNow)
            return Unauthorized();
        if (!await users.CheckPasswordAsync(user, request.Password))
        {
            EnsureSucceeded(await users.AccessFailedAsync(user));
            return Unauthorized();
        }

        var portalAccountExists = await db.MemberPortalAccounts
            .IgnoreQueryFilters()
            .AnyAsync(x => x.UserId == user.Id && x.IsActive, cancellationToken);
        if (!portalAccountExists)
            return Unauthorized();

        var authenticationMethod = "member_pwd";
        if (user.TwoFactorEnabled)
        {
            if (string.IsNullOrWhiteSpace(request.AuthenticatorCode))
            {
                SetNoStoreHeaders();
                return Accepted(new LoginChallengeResponse(true, false));
            }
            if (!await VerifyAuthenticatorCodeAsync(user, request.AuthenticatorCode))
            {
                EnsureSucceeded(await users.AccessFailedAsync(user));
                return Unauthorized();
            }
            authenticationMethod = "member_mfa";
        }

        EnsureSucceeded(await users.ResetAccessFailedCountAsync(user));
        requestContext.SetActor(user.Id);
        var issuance = tokenIssuer.Issue(
            user,
            authenticationMethod: authenticationMethod,
            additionalClaims: new Dictionary<string, string>
            {
                ["member_portal"] = "true"
            });
        db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            FamilyId = issuance.FamilyId,
            TokenHash = issuance.RefreshTokenHash,
            AuthenticationMethod = authenticationMethod,
            ExpiresAt = issuance.RefreshExpiresAt
        });
        await db.SaveChangesAsync(cancellationToken);
        SetNoStoreHeaders();
        SetMemberRefreshCookie(issuance);
        return Ok(new AuthenticationResponse(issuance.AccessToken, "Bearer", issuance.AccessExpiresAt));
    }

    [HttpGet("mfa/status")]
    [Authorize]
    public async Task<ActionResult<MfaStatusResponse>> GetMfaStatus()
    {
        var user = await GetAuthenticatedUser();
        return user is null
            ? Unauthorized()
            : Ok(new MfaStatusResponse(user.TwoFactorEnabled, user.EmailOtpEnabled, emailDelivery.IsConfigured));
    }

    [HttpPost("mfa/email-otp/request")]
    [AllowAnonymous]
    public async Task<ActionResult<EmailOtpSendResponse>> RequestEmailOtp(
        RequestEmailOtpRequest request,
        CancellationToken cancellationToken)
    {
        SetNoStoreHeaders();
        var user = await users.FindByEmailAsync(request.Email.Trim());
        if (user is null || !user.IsActive || !user.EmailConfirmed || IsLocked(user))
            return Unauthorized();
        if (!await users.CheckPasswordAsync(user, request.Password))
        {
            EnsureSucceeded(await users.AccessFailedAsync(user));
            return Unauthorized();
        }
        if (!user.TwoFactorEnabled || !user.EmailOtpEnabled)
            return Unauthorized();
        if (!emailDelivery.IsConfigured)
            return StatusCode(StatusCodes.Status503ServiceUnavailable, "Email delivery is unavailable.");

        MfaEmailOtpSendResult sendResult;
        try
        {
            sendResult = await emailOtp.SendAsync(user, cancellationToken);
        }
        catch (EmailDeliveryException exception)
        {
            logger.LogError(exception, "Could not deliver MFA email code for user {UserId}.", user.Id);
            return StatusCode(StatusCodes.Status503ServiceUnavailable, "The sign-in code could not be delivered.");
        }

        if (sendResult.Status == MfaEmailOtpSendStatus.RateLimited)
        {
            Response.Headers.RetryAfter = sendResult.RetryAfterSeconds.ToString(
                System.Globalization.CultureInfo.InvariantCulture);
            return StatusCode(StatusCodes.Status429TooManyRequests, "Wait before requesting another sign-in code.");
        }

        return Accepted(new EmailOtpSendResponse(600, sendResult.RetryAfterSeconds));
    }

    [HttpPost("mfa/email-otp")]
    [Authorize]
    public async Task<IActionResult> SetEmailOtp(
        SetEmailOtpRequest request,
        CancellationToken cancellationToken)
    {
        var user = await GetAuthenticatedUser();
        if (user is null) return Unauthorized();
        if (!user.TwoFactorEnabled) return Conflict("Enable authenticator MFA before changing email OTP.");
        if (user.EmailOtpEnabled == request.Enabled) return NoContent();
        if (IsLocked(user)) return StatusCode(StatusCodes.Status423Locked, "The account is temporarily locked.");
        if (request.Enabled && !emailDelivery.IsConfigured)
            return StatusCode(StatusCodes.Status503ServiceUnavailable, "Email delivery is not configured.");
        if (!await users.CheckPasswordAsync(user, request.Password))
        {
            await RecordFailedAttempt(user);
            return Unauthorized();
        }
        if (!await VerifySecondFactorAsync(user, request.AuthenticatorCode, request.RecoveryCode))
        {
            await RecordFailedAttempt(user);
            return Unauthorized();
        }

        user.EmailOtpEnabled = request.Enabled;
        if (!request.Enabled)
        {
            var challenge = await db.MfaEmailOtpChallenges
                .SingleOrDefaultAsync(x => x.UserId == user.Id, cancellationToken);
            if (challenge is not null)
            {
                db.MfaEmailOtpChallenges.Remove(challenge);
            }
        }
        EnsureSucceeded(await users.UpdateAsync(user));

        EnsureSucceeded(await users.ResetAccessFailedCountAsync(user));
        await RevokeAllRefreshTokens(user.Id, cancellationToken);
        ClearRefreshCookie();
        SetNoStoreHeaders();
        return NoContent();
    }

    [HttpPost("mfa/setup")]
    [Authorize]
    public async Task<ActionResult<MfaSetupResponse>> SetupMfa(MfaSetupRequest request)
    {
        var user = await GetAuthenticatedUser();
        if (user is null) return Unauthorized();
        if (user.TwoFactorEnabled) return Conflict("Authenticator MFA is already enabled.");
        if (IsLocked(user)) return StatusCode(StatusCodes.Status423Locked, "The account is temporarily locked.");
        if (!await users.CheckPasswordAsync(user, request.Password))
        {
            await RecordFailedAttempt(user);
            return Unauthorized();
        }

        EnsureSucceeded(await users.ResetAuthenticatorKeyAsync(user));
        var sharedKey = await users.GetAuthenticatorKeyAsync(user);
        if (string.IsNullOrWhiteSpace(sharedKey))
        {
            throw new InvalidOperationException("The authenticator setup key could not be generated.");
        }

        const string issuer = "Credora";
        var accountName = user.Email ?? user.UserName ?? user.Id.ToString();
        var label = Uri.EscapeDataString($"{issuer}:{accountName}");
        var otpAuthUri =
            $"otpauth://totp/{label}?secret={sharedKey}&issuer={Uri.EscapeDataString(issuer)}&digits=6&period=30";

        SetNoStoreHeaders();
        return Ok(new MfaSetupResponse(sharedKey, otpAuthUri, accountName, issuer));
    }

    [HttpPost("mfa/enable")]
    [Authorize]
    public async Task<ActionResult<EnableMfaResponse>> EnableMfa(
        VerifyAuthenticatorRequest request,
        CancellationToken cancellationToken)
    {
        var user = await GetAuthenticatedUser();
        if (user is null) return Unauthorized();
        if (user.TwoFactorEnabled) return Conflict("Authenticator MFA is already enabled.");
        if (IsLocked(user)) return StatusCode(StatusCodes.Status423Locked, "The account is temporarily locked.");
        if (!await VerifyAuthenticatorCodeAsync(user, request.Code))
        {
            await RecordFailedAttempt(user);
            return BadRequest("The authenticator code is invalid or expired.");
        }

        EnsureSucceeded(await users.ResetAccessFailedCountAsync(user));
        EnsureSucceeded(await users.SetTwoFactorEnabledAsync(user, true));
        var recoveryCodes = (await users.GenerateNewTwoFactorRecoveryCodesAsync(user, 10))?.ToArray();
        if (recoveryCodes is null || recoveryCodes.Length != 10)
        {
            throw new InvalidOperationException("Recovery codes could not be generated.");
        }

        await RevokeAllRefreshTokens(user.Id, cancellationToken);
        ClearRefreshCookie();
        SetNoStoreHeaders();
        return Ok(new EnableMfaResponse(recoveryCodes));
    }

    [HttpPost("mfa/disable")]
    [Authorize]
    public async Task<IActionResult> DisableMfa(
        DisableMfaRequest request,
        CancellationToken cancellationToken)
    {
        var user = await GetAuthenticatedUser();
        if (user is null) return Unauthorized();
        if (!user.TwoFactorEnabled) return Conflict("Authenticator MFA is not enabled.");
        if (IsLocked(user)) return StatusCode(StatusCodes.Status423Locked, "The account is temporarily locked.");
        if (!await users.CheckPasswordAsync(user, request.Password))
        {
            await RecordFailedAttempt(user);
            return Unauthorized();
        }
        if (!await VerifySecondFactorAsync(user, request.AuthenticatorCode, request.RecoveryCode))
        {
            await RecordFailedAttempt(user);
            return Unauthorized();
        }

        EnsureSucceeded(await users.SetTwoFactorEnabledAsync(user, false));
        EnsureSucceeded(await users.ResetAuthenticatorKeyAsync(user));
        user.EmailOtpEnabled = false;
        var emailChallenge = await db.MfaEmailOtpChallenges
            .SingleOrDefaultAsync(x => x.UserId == user.Id, cancellationToken);
        if (emailChallenge is not null)
        {
            db.MfaEmailOtpChallenges.Remove(emailChallenge);
        }
        EnsureSucceeded(await users.UpdateAsync(user));
        EnsureSucceeded(await users.ResetAccessFailedCountAsync(user));
        await RevokeAllRefreshTokens(user.Id, cancellationToken);
        ClearRefreshCookie();
        SetNoStoreHeaders();
        return NoContent();
    }

    [HttpPost("mfa/recovery-codes")]
    [Authorize]
    public async Task<ActionResult<EnableMfaResponse>> RegenerateRecoveryCodes(
        RegenerateRecoveryCodesRequest request,
        CancellationToken cancellationToken)
    {
        var user = await GetAuthenticatedUser();
        if (user is null) return Unauthorized();
        if (!user.TwoFactorEnabled) return Conflict("Authenticator MFA is not enabled.");
        if (IsLocked(user)) return StatusCode(StatusCodes.Status423Locked, "The account is temporarily locked.");
        if (!await users.CheckPasswordAsync(user, request.Password))
        {
            await RecordFailedAttempt(user);
            return Unauthorized();
        }
        if (!await VerifySecondFactorAsync(user, request.AuthenticatorCode, request.RecoveryCode))
        {
            await RecordFailedAttempt(user);
            return Unauthorized();
        }

        EnsureSucceeded(await users.ResetAccessFailedCountAsync(user));
        var recoveryCodes = (await users.GenerateNewTwoFactorRecoveryCodesAsync(user, 10))?.ToArray();
        if (recoveryCodes is null || recoveryCodes.Length != 10)
        {
            throw new InvalidOperationException("Recovery codes could not be generated.");
        }

        await RevokeAllRefreshTokens(user.Id, cancellationToken);
        ClearRefreshCookie();
        SetNoStoreHeaders();
        return Ok(new EnableMfaResponse(recoveryCodes));
    }

    [HttpPost("/api/v1/member/auth/refresh")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthenticationResponse>> MemberRefresh(CancellationToken cancellationToken)
    {
        if (!Request.Cookies.TryGetValue(RefreshCookieName, out var rawToken) || string.IsNullOrWhiteSpace(rawToken))
            return Unauthorized();
        var hash = JwtTokenIssuer.HashRefreshToken(rawToken);
        var storedToken = await db.RefreshTokens.Include(x => x.User)
            .FirstOrDefaultAsync(x => x.TokenHash == hash, cancellationToken);
        if (storedToken is null ||
            storedToken.RevokedAt.HasValue ||
            storedToken.ExpiresAt <= DateTimeOffset.UtcNow ||
            !storedToken.AuthenticationMethod.StartsWith("member_", StringComparison.Ordinal) ||
            !storedToken.User.IsActive ||
            !storedToken.User.EmailConfirmed)
            return Unauthorized();

        var portalAccountExists = await db.MemberPortalAccounts.IgnoreQueryFilters()
            .AnyAsync(x => x.UserId == storedToken.UserId && x.IsActive, cancellationToken);
        if (!portalAccountExists)
            return Unauthorized();

        var issuance = tokenIssuer.Issue(
            storedToken.User,
            storedToken.FamilyId,
            storedToken.AuthenticationMethod,
            new Dictionary<string, string> { ["member_portal"] = "true" });
        storedToken.RevokedAt = DateTimeOffset.UtcNow;
        storedToken.ReplacedByTokenHash = issuance.RefreshTokenHash;
        storedToken.Version++;
        db.RefreshTokens.Add(new RefreshToken
        {
            UserId = storedToken.UserId,
            FamilyId = storedToken.FamilyId,
            TokenHash = issuance.RefreshTokenHash,
            AuthenticationMethod = storedToken.AuthenticationMethod,
            ExpiresAt = issuance.RefreshExpiresAt
        });
        await db.SaveChangesAsync(cancellationToken);
        SetNoStoreHeaders();
        SetMemberRefreshCookie(issuance);
        return Ok(new AuthenticationResponse(issuance.AccessToken, "Bearer", issuance.AccessExpiresAt));
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthenticationResponse>> Refresh(CancellationToken cancellationToken)
    {
        if (!Request.Cookies.TryGetValue(RefreshCookieName, out var rawToken) || string.IsNullOrWhiteSpace(rawToken))
        {
            ClearRefreshCookie();
            return Unauthorized();
        }

        var hash = JwtTokenIssuer.HashRefreshToken(rawToken);
        var storedToken = await db.RefreshTokens
            .Include(x => x.User)
            .FirstOrDefaultAsync(x => x.TokenHash == hash, cancellationToken);
        if (storedToken is null)
        {
            ClearRefreshCookie();
            return Unauthorized();
        }

        if (storedToken.RevokedAt.HasValue)
        {
            await RevokeFamily(storedToken.UserId, storedToken.FamilyId, cancellationToken);
            ClearRefreshCookie();
            return Unauthorized();
        }

        if (storedToken.ExpiresAt <= DateTimeOffset.UtcNow ||
            !storedToken.User.IsActive ||
            !storedToken.User.EmailConfirmed)
        {
            ClearRefreshCookie();
            return Unauthorized();
        }

        var memberClaims = storedToken.AuthenticationMethod.StartsWith("member_", StringComparison.Ordinal)
            ? new Dictionary<string, string> { ["member_portal"] = "true" }
            : null;
        var issuance = tokenIssuer.Issue(
            storedToken.User,
            storedToken.FamilyId,
            storedToken.AuthenticationMethod,
            memberClaims);
        requestContext.SetActor(storedToken.UserId);
        storedToken.RevokedAt = DateTimeOffset.UtcNow;
        storedToken.ReplacedByTokenHash = issuance.RefreshTokenHash;
        storedToken.Version++;
        db.RefreshTokens.Add(new RefreshToken
        {
            UserId = storedToken.UserId,
            FamilyId = storedToken.FamilyId,
            TokenHash = issuance.RefreshTokenHash,
            AuthenticationMethod = storedToken.AuthenticationMethod,
            ExpiresAt = issuance.RefreshExpiresAt
        });

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            requestContext.SetActor(storedToken.UserId);
            await RevokeFamily(storedToken.UserId, storedToken.FamilyId, cancellationToken);
            ClearRefreshCookie();
            return Unauthorized();
        }

        SetNoStoreHeaders();
        SetRefreshCookie(issuance);
        return Ok(new AuthenticationResponse(issuance.AccessToken, "Bearer", issuance.AccessExpiresAt));
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirst("sub")?.Value;
        if (Guid.TryParse(userIdValue, out var userId) &&
            Request.Cookies.TryGetValue(RefreshCookieName, out var rawToken) &&
            !string.IsNullOrWhiteSpace(rawToken))
        {
            requestContext.SetActor(userId);
            var hash = JwtTokenIssuer.HashRefreshToken(rawToken);
            var token = await db.RefreshTokens.FirstOrDefaultAsync(
                x => x.UserId == userId && x.TokenHash == hash,
                cancellationToken);
            if (token is not null)
            {
                await RevokeFamily(userId, token.FamilyId, cancellationToken);
            }
        }

        ClearRefreshCookie();
        if (Guid.TryParse(userIdValue, out var logoutUserId))
        {
            await AddLogoutAuditEventsAsync(logoutUserId, cancellationToken);
        }
        return NoContent();
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword(
        ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        SetNoStoreHeaders();
        if (User.HasClaim("member_portal", "true")) return Forbid();

        var user = await GetAuthenticatedUser();
        if (user is null) return Unauthorized();
        if (!user.IsPlatformAdministrator &&
            !await db.OrganizationUserAssignments.IgnoreQueryFilters()
                .AnyAsync(x => x.UserId == user.Id && x.IsActive, cancellationToken))
        {
            return Forbid();
        }
        if (IsLocked(user))
            return StatusCode(StatusCodes.Status423Locked, "The account is temporarily locked.");
        if (!await users.CheckPasswordAsync(user, request.CurrentPassword))
        {
            await RecordFailedAttempt(user);
            return BadRequest("Current password is incorrect.");
        }
        if (request.CurrentPassword == request.NewPassword)
            return BadRequest("Choose a new password that is different from your current password.");

        EnsureSucceeded(await users.ResetAccessFailedCountAsync(user));
        await using var transaction = db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(cancellationToken)
            : null;
        var result = await users.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
        {
            return BadRequest(result.Errors.Select(error => error.Description).ToArray());
        }

        await RevokeAllRefreshTokens(user.Id, cancellationToken);
        if (transaction is not null) await transaction.CommitAsync(cancellationToken);

        ClearRefreshCookie();
        Response.Cookies.Delete(RefreshCookieName, new CookieOptions
        {
            HttpOnly = true,
            Secure = !environment.IsDevelopment(),
            SameSite = SameSiteMode.Strict,
            Path = "/api/v1/member"
        });
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<CurrentUserResponse>> GetCurrentUser(CancellationToken cancellationToken)
    {
        var userIdValue = User.FindFirst("sub")?.Value;
        if (!Guid.TryParse(userIdValue, out var userId)) return Unauthorized();

        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null || !user.IsActive || !user.EmailConfirmed) return Unauthorized();

        var assignments = await db.OrganizationUserAssignments
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Include(x => x.Role)
            .ThenInclude(x => x.Permissions)
            .Include(x => x.RoleAssignments)
            .ThenInclude(x => x.Role)
            .ThenInclude(x => x.Permissions)
            .Where(x => x.UserId == userId && x.IsActive)
            .ToListAsync(cancellationToken);
        var organizationIds = assignments.Select(x => x.OrganizationId).ToArray();
        var branchIds = assignments
            .Where(x => x.BranchId.HasValue)
            .Select(x => x.BranchId!.Value)
            .Distinct()
            .ToArray();
        var organizations = await db.Organizations.AsNoTracking()
            .Where(x => organizationIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, cancellationToken);
        var branchesByAssignment = (await db.Branches.IgnoreQueryFilters().AsNoTracking()
                .Where(x => branchIds.Contains(x.Id))
                .ToListAsync(cancellationToken))
            .ToDictionary(x => (x.Id, x.OrganizationId));

        var access = assignments
            .Where(x => organizations.ContainsKey(x.OrganizationId))
            .Select(x =>
            {
                var organization = organizations[x.OrganizationId];
                var branch = x.BranchId is Guid branchId &&
                             branchesByAssignment.TryGetValue((branchId, x.OrganizationId), out var assignedBranch)
                    ? assignedBranch
                    : null;
                var roles = x.RoleAssignments
                    .Select(roleAssignment => roleAssignment.Role)
                    .Append(x.Role)
                    .DistinctBy(role => role.Id)
                    .ToArray();
                return new OrganizationAccessSummary(
                    organization.Id,
                    organization.Code,
                    organization.Name,
                    x.Role.Code,
                    x.BranchId,
                    roles.SelectMany(role => role.Permissions)
                        .Select(permission => permission.PermissionCode)
                        .Distinct(StringComparer.Ordinal)
                        .Order()
                        .ToArray(),
                    branch?.Code,
                    branch?.Name,
                    roles.Select(role => role.Code).Distinct(StringComparer.Ordinal).Order().ToArray());
            })
            .OrderBy(x => x.Name)
            .ToArray();

        return Ok(new CurrentUserResponse(
            user.Id,
            user.Email ?? string.Empty,
            user.DisplayName,
            user.IsPlatformAdministrator,
            access));
    }

    private async Task RevokeFamily(Guid userId, Guid familyId, CancellationToken cancellationToken)
    {
        var tokens = await db.RefreshTokens
            .Where(x => x.UserId == userId && x.FamilyId == familyId && x.RevokedAt == null)
            .ToListAsync(cancellationToken);
        var now = DateTimeOffset.UtcNow;
        foreach (var token in tokens)
        {
            token.RevokedAt = now;
            token.Version++;
        }

        if (tokens.Count > 0) await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<CredoraUser?> GetAuthenticatedUser()
    {
        var userIdValue = User.FindFirst("sub")?.Value;
        if (!Guid.TryParse(userIdValue, out var userId)) return null;
        var user = await users.FindByIdAsync(userId.ToString());
        return user is { IsActive: true, EmailConfirmed: true } ? user : null;
    }

    private async Task<bool> VerifySecondFactorAsync(
        CredoraUser user,
        string? authenticatorCode,
        string? recoveryCode)
    {
        var hasAuthenticatorCode = !string.IsNullOrWhiteSpace(authenticatorCode);
        var hasRecoveryCode = !string.IsNullOrWhiteSpace(recoveryCode);
        if (hasAuthenticatorCode == hasRecoveryCode) return false;

        return hasAuthenticatorCode
            ? await VerifyAuthenticatorCodeAsync(user, authenticatorCode!)
            : (await users.RedeemTwoFactorRecoveryCodeAsync(user, recoveryCode!.Trim())).Succeeded;
    }

    private async Task<bool> VerifyAuthenticatorCodeAsync(CredoraUser user, string code)
    {
        var normalizedCode = code.Replace(" ", string.Empty, StringComparison.Ordinal).Trim();
        if (normalizedCode.Length != 6 || normalizedCode.Any(character => !char.IsAsciiDigit(character)))
        {
            return false;
        }

        return await users.VerifyTwoFactorTokenAsync(
            user,
            TokenOptions.DefaultAuthenticatorProvider,
            normalizedCode);
    }

    private async Task RevokeAllRefreshTokens(Guid userId, CancellationToken cancellationToken)
    {
        requestContext.SetActor(userId);
        var tokens = await db.RefreshTokens
            .Where(x => x.UserId == userId && x.RevokedAt == null)
            .ToListAsync(cancellationToken);
        var now = DateTimeOffset.UtcNow;
        foreach (var token in tokens)
        {
            token.RevokedAt = now;
            token.Version++;
        }

        if (tokens.Count > 0) await db.SaveChangesAsync(cancellationToken);
    }

    private static bool IsLocked(CredoraUser user) =>
        user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTimeOffset.UtcNow;

    private async Task RecordFailedAttempt(CredoraUser user)
    {
        EnsureSucceeded(await users.AccessFailedAsync(user));
    }

    private void SetRefreshCookie(TokenIssuance issuance)
    {
        Response.Cookies.Append(RefreshCookieName, issuance.RefreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = !environment.IsDevelopment(),
            SameSite = SameSiteMode.Strict,
            Path = "/api/v1/auth",
            Expires = issuance.RefreshExpiresAt,
            IsEssential = true
        });
    }

    private void SetMemberRefreshCookie(TokenIssuance issuance)
    {
        Response.Cookies.Append(RefreshCookieName, issuance.RefreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = !environment.IsDevelopment(),
            SameSite = SameSiteMode.Strict,
            Path = "/api/v1/member",
            Expires = issuance.RefreshExpiresAt,
            IsEssential = true
        });
    }

    private void ClearRefreshCookie()
    {
        Response.Cookies.Delete(RefreshCookieName, new CookieOptions
        {
            HttpOnly = true,
            Secure = !environment.IsDevelopment(),
            SameSite = SameSiteMode.Strict,
            Path = "/api/v1/auth"
        });
    }

    private async Task AddLoginAuditEventsAsync(CredoraUser user, CancellationToken cancellationToken)
    {
        await AddAuthenticationAuditEventsAsync(
            user,
            "Login",
            "/api/v1/auth/login",
            cancellationToken);
    }

    private async Task AddLogoutAuditEventsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null) return;
        await AddAuthenticationAuditEventsAsync(
            user,
            "Logout",
            "/api/v1/auth/logout",
            cancellationToken);
    }

    private async Task AddAuthenticationAuditEventsAsync(
        CredoraUser user,
        string action,
        string route,
        CancellationToken cancellationToken)
    {
        var organizationIds = await db.OrganizationUserAssignments.IgnoreQueryFilters()
            .Where(x => x.UserId == user.Id && x.IsActive)
            .Select(x => x.OrganizationId)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (organizationIds.Count == 0) return;
        var now = DateTimeOffset.UtcNow;
        foreach (var organizationId in organizationIds)
        {
            requestContext.SetOrganization(organizationId);
            db.AuditEvents.Add(new AuditEvent
            {
                OrganizationId = organizationId,
                ActorUserId = user.Id,
                CreatedById = user.Id,
                ActorName = string.IsNullOrWhiteSpace(user.DisplayName)
                    ? user.Email ?? "Unknown staff"
                    : user.DisplayName,
                HttpMethod = "POST",
                RouteTemplate = route,
                ResourceType = "authentication",
                ResourceId = null,
                Action = action,
                StatusCode = 200,
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                UserAgent = HttpContext.Request.Headers.UserAgent.ToString()[..Math.Min(HttpContext.Request.Headers.UserAgent.ToString().Length, 500)],
                CreatedAt = now
            });
            await db.SaveChangesAsync(cancellationToken);
        }
    }

    private void SetNoStoreHeaders()
    {
        Response.Headers["Cache-Control"] = "no-store";
        Response.Headers["Pragma"] = "no-cache";
    }

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException("The identity operation could not be completed.");
        }
    }
}
