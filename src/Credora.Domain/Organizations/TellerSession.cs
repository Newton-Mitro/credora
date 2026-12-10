using Credora.Domain.Common;

namespace Credora.Domain.Organizations;

public sealed class TellerSession : OrganizationScopedEntity
{
    public Guid BranchBusinessDayId { get; set; }
    public Guid TellerUserId { get; set; }
    public DateTimeOffset OpenedAt { get; set; }
    public decimal OpeningCash { get; set; }
    public decimal? ClosingCash { get; set; }
    public decimal? CashVariance { get; set; }
    public string? VarianceReason { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public DateTimeOffset? ClosedAt { get; set; }
    public Guid? ClosedById { get; set; }
    public bool IsClosed { get; set; }
    public BranchBusinessDay? BranchBusinessDay { get; set; }
}
