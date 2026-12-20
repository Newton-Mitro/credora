using Microsoft.AspNetCore.Identity;

namespace Credora.Infrastructure.Identity;

public sealed class CredoraUser : IdentityUser<Guid>
{
    public string DisplayName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public bool IsPlatformAdministrator { get; set; }
    public bool EmailOtpEnabled { get; set; }
    public Guid? ProfilePhotoId { get; set; }
    public string? ProfilePhotoContentType { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
