using Credora.Domain.Common;
using Credora.Domain.Memberships;

namespace Credora.Domain.Shares;

public sealed class ShareAccount : OrganizationScopedEntity
{
    public Guid MemberId { get; set; }
    public Guid ShareProductId { get; set; }
    public string AccountReference { get; set; } = string.Empty;
    public string CurrencyCode { get; set; } = string.Empty;
    public DateTimeOffset OpenedAt { get; set; }
    public Guid OpenedById { get; set; }
    public int Revision { get; set; }
    public Member? Member { get; set; }
    public ShareProduct? ShareProduct { get; set; }
}
