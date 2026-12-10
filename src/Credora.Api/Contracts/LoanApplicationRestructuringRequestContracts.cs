using System.ComponentModel.DataAnnotations;

namespace Credora.Api.Contracts;

public sealed record LoanApplicationRestructuringRequestRequest(
    Guid IdempotencyKey,
    [param: Required, StringLength(1000, MinimumLength = 1)] string RequestNotes);

public sealed record LoanApplicationRestructuringAssessmentRequest(
    [param: Required, StringLength(1000, MinimumLength = 1)] string AssessmentNotes);

public sealed record LoanApplicationRestructuringRequestResponse(
    Guid Id,
    Guid IdempotencyKey,
    string RequestNotes,
    Guid RequestedByUserId,
    DateTimeOffset RequestedAt,
    LoanApplicationRestructuringAssessmentResponse? Assessment);

public sealed record LoanApplicationRestructuringAssessmentResponse(
    Guid Id,
    string AssessmentNotes,
    Guid AssessedByUserId,
    DateTimeOffset AssessedAt);
