using System.ComponentModel.DataAnnotations;
using Credora.Domain.Loans;

namespace Credora.Api.Contracts;

public sealed record LoanApplicationRestructuringRequestRequest(
    Guid IdempotencyKey,
    [param: Required, StringLength(1000, MinimumLength = 1)] string RequestNotes);

public sealed record LoanApplicationRestructuringAssessmentRequest(
    [param: Required, StringLength(1000, MinimumLength = 1)] string AssessmentNotes);

public sealed record LoanApplicationRestructuringApprovalRequest(
    decimal ReplacementPrincipalAmount,
    int ReplacementTermMonths,
    DateOnly EffectiveDate,
    [param: Required, StringLength(1000, MinimumLength = 1)] string ApprovalNotes);

public sealed record LoanApplicationRestructuringRequestResponse(
    Guid Id,
    Guid IdempotencyKey,
    string RequestNotes,
    Guid RequestedByUserId,
    DateTimeOffset RequestedAt,
    LoanApplicationRestructuringAssessmentResponse? Assessment,
    LoanApplicationRestructuringStatus Status = LoanApplicationRestructuringStatus.Pending,
    decimal? ReplacementPrincipalAmount = null,
    int? ReplacementTermMonths = null,
    DateOnly? EffectiveDate = null,
    Guid? ApprovedByUserId = null,
    DateTimeOffset? ApprovedAt = null,
    string? ApprovalNotes = null);

public sealed record LoanApplicationRestructuringAssessmentResponse(
    Guid Id,
    string AssessmentNotes,
    Guid AssessedByUserId,
    DateTimeOffset AssessedAt);
