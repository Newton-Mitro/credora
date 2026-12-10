using Credora.Domain.Common;

namespace Credora.Infrastructure.Identity;

public sealed class RefreshToken : AuditableEntity
{
    public Guid UserId { get; set; }
    public Guid FamilyId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public string AuthenticationMethod { get; set; } = "pwd";
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
    public string? ReplacedByTokenHash { get; set; }
    public int Version { get; set; }
    public CredoraUser User { get; set; } = null!;
}
