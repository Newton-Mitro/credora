using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace Credora.Api.Contracts;

public sealed record UpdateAccountProfileRequest(
    [param: Required, StringLength(100, MinimumLength = 2)] string DisplayName);

public sealed record RequestAccountEmailChange(
    [param: Required, EmailAddress, StringLength(256)] string Email,
    [param: Required, StringLength(256)] string CurrentPassword);

public sealed record ConfirmAccountEmailChange(
    [param: Required] Guid UserId,
    [param: Required, EmailAddress, StringLength(256)] string Email,
    [param: Required] string Token);

public sealed record UploadAccountProfilePhoto(
    [param: Required] IFormFile Photo);
