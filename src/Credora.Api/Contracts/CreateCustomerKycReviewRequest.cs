using System.ComponentModel.DataAnnotations;
using Credora.Domain.Customers;

namespace Credora.Api.Contracts;

public sealed record CreateCustomerKycReviewRequest(
    CustomerKycDecision Decision,
    [param: Required, StringLength(2000, MinimumLength = 1)] string EvidenceSummary,
    [param: StringLength(1000)] string? Notes) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!Enum.IsDefined(Decision))
        {
            yield return new ValidationResult("KYC decision is invalid.", [nameof(Decision)]);
        }

        if (string.IsNullOrWhiteSpace(EvidenceSummary))
        {
            yield return new ValidationResult("Evidence summary is required.", [nameof(EvidenceSummary)]);
        }
    }
}
