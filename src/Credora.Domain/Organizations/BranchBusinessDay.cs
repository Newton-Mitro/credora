using Credora.Domain.Common;

namespace Credora.Domain.Organizations;

public sealed class BranchBusinessDay : OrganizationScopedEntity
{
    public Guid BranchId { get; set; }
    public DateOnly BusinessDate { get; set; }
    public DateTimeOffset OpenedAt { get; set; }
    public Guid? OpenedById { get; set; }
    public DateTimeOffset? ClosedAt { get; set; }
    public Guid? ClosedById { get; set; }
    public bool IsClosed { get; set; }
    public decimal? ExpectedCashTotal { get; set; }
    public decimal? CountedCashTotal { get; set; }
    public decimal? CashVarianceTotal { get; set; }
    public int? CashVarianceCount { get; set; }
    public string? CashVarianceAcknowledgementReason { get; set; }
    public Branch? Branch { get; set; }
}
