using Credora.Domain.Common;

namespace Credora.Domain.Organizations;

public enum TellerCashTransferStatus
{
    Pending,
    Accepted,
    Cancelled
}

public sealed class TellerCashTransfer : OrganizationScopedEntity
{
    public Guid FromTellerSessionId { get; set; }
    public Guid ToTellerSessionId { get; set; }
    public decimal Amount { get; set; }
    public string Reason { get; set; } = string.Empty;
    public TellerCashTransferStatus Status { get; set; }
    public DateTimeOffset RequestedAt { get; set; }
    public Guid RequestedById { get; set; }
    public DateTimeOffset? ResolvedAt { get; set; }
    public Guid? ResolvedById { get; set; }
}
