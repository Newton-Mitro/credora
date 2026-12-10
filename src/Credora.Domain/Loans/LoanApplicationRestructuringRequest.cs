using Credora.Domain.Common;

namespace Credora.Domain.Loans;

public sealed class LoanApplicationRestructuringRequest : OrganizationScopedEntity
{
    public Guid LoanApplicationId { get; set; }
    public Guid IdempotencyKey { get; set; }
    public Guid RequestedByUserId { get; set; }
    public DateTimeOffset RequestedAt { get; set; }
    public string RequestNotes { get; set; } = string.Empty;
    public LoanApplicationRestructuringAssessment? Assessment { get; set; }
}

public sealed class LoanApplicationRestructuringAssessment : OrganizationScopedEntity
{
    public Guid RestructuringRequestId { get; set; }
    public Guid AssessedByUserId { get; set; }
    public DateTimeOffset AssessedAt { get; set; }
    public string AssessmentNotes { get; set; } = string.Empty;
}
