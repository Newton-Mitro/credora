using System.ComponentModel.DataAnnotations;

namespace Credora.Api.Contracts;

public sealed record CreateOrganizationInvitationRequest(
    [param: Required, EmailAddress, StringLength(256)] string Email,
    [param: Required, StringLength(100, MinimumLength = 2)] string DisplayName,
    Guid RoleId,
    Guid? BranchId = null) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (RoleId == Guid.Empty)
        {
            yield return new ValidationResult("Select an organization role.", [nameof(RoleId)]);
        }
    }
}

public sealed record CreateOrganizationOwnerInvitationRequest(
    [param: Required, EmailAddress, StringLength(256)] string Email,
    [param: Required, StringLength(100, MinimumLength = 2)] string DisplayName);

public sealed record AddExistingOrganizationOwnerRequest(
    [param: Required, EmailAddress, StringLength(256)] string Email);

public sealed record AcceptOrganizationInvitationRequest(
    Guid InvitationId,
    [param: Required, StringLength(256, MinimumLength = 20)] string Token,
    [param: Required, StringLength(128, MinimumLength = 12)] string Password);

public sealed record OrganizationInvitationResponse(
    Guid Id,
    string Email,
    DateTimeOffset ExpiresAt);
