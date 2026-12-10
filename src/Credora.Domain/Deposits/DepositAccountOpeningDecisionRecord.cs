using Credora.Domain.Common;

namespace Credora.Domain.Deposits;

public sealed class DepositAccountOpeningDecisionRecord : OrganizationScopedEntity
{
    public Guid DepositAccountId { get; set; }
    public DepositAccountDecision Decision { get; set; }
    public Guid ApproverUserId { get; set; }
    public DateTimeOffset DecidedAt { get; set; }
    public string Notes { get; set; } = string.Empty;
    public DepositAccount DepositAccount { get; set; } = null!;
}
