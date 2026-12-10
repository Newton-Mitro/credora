using Credora.Domain.Common;

namespace Credora.Domain.Loans;

public sealed class LoanApplicationApproval : OrganizationScopedEntity
{
    public Guid LoanApplicationId { get; set; }
    public LoanApprovalDecision Decision { get; set; }
    public Guid ApproverUserId { get; set; }
    public DateTimeOffset DecidedAt { get; set; }
    public string Notes { get; set; } = string.Empty;
}
