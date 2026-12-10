using System.ComponentModel.DataAnnotations;
using Credora.Domain.Loans;

namespace Credora.Api.Contracts;

public sealed record LoanEligibilityAssessmentRequest(
    [param: Required, EnumDataType(typeof(LoanEligibilityDecision))] LoanEligibilityDecision? Decision,
    [param: Required, StringLength(1000, MinimumLength = 1)] string Notes);
