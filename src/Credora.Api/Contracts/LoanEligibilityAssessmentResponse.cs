using Credora.Domain.Loans;

namespace Credora.Api.Contracts;

public sealed record LoanEligibilityAssessmentResponse(
    Guid Id,
    LoanEligibilityDecision Decision,
    Guid ReviewerUserId,
    DateTimeOffset AssessedAt,
    string Notes);
