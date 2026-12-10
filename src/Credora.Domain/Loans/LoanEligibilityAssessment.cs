using Credora.Domain.Common;

namespace Credora.Domain.Loans;

public sealed class LoanEligibilityAssessment : OrganizationScopedEntity
{
    public Guid LoanApplicationId { get; set; }
    public LoanEligibilityDecision Decision { get; set; }
    public Guid ReviewerUserId { get; set; }
    public DateTimeOffset AssessedAt { get; set; }
    public string Notes { get; set; } = string.Empty;
}
