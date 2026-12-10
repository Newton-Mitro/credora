using System.ComponentModel.DataAnnotations;
using Credora.Domain.Customers;

namespace Credora.Api.Contracts;

public sealed record CreateCustomerRequest(
    CustomerType CustomerType,
    string? OrganizationName,
    string? FirstName,
    string? LastName,
    DateOnly? DateOfBirth,
    string? NationalId,
    string? PassportNumber,
    string? Phone,
    string? Email,
    string? Address) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!Enum.IsDefined(CustomerType))
        {
            yield return new ValidationResult("Customer type is invalid.", [nameof(CustomerType)]);
        }
        else if (CustomerType == CustomerType.Individual &&
                 (string.IsNullOrWhiteSpace(FirstName) || string.IsNullOrWhiteSpace(LastName)))
        {
            yield return new ValidationResult("First and last name are required for individuals.", [nameof(FirstName), nameof(LastName)]);
        }
        else if (CustomerType == CustomerType.Organization && string.IsNullOrWhiteSpace(OrganizationName))
        {
            yield return new ValidationResult("Organization name is required for organizations.", [nameof(OrganizationName)]);
        }

        if (DateOfBirth > DateOnly.FromDateTime(DateTime.UtcNow))
        {
            yield return new ValidationResult("Date of birth cannot be in the future.", [nameof(DateOfBirth)]);
        }
    }
}
