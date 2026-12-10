using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Credora.Api.Contracts;

namespace Credora.Tests;

public sealed class RecordRequestValidationTests
{
    [Theory]
    [InlineData(typeof(LoginRequest), nameof(LoginRequest.Email))]
    [InlineData(typeof(LoginRequest), nameof(LoginRequest.Password))]
    [InlineData(typeof(CreateCustomerKycReviewRequest), nameof(CreateCustomerKycReviewRequest.EvidenceSummary))]
    [InlineData(typeof(CreateCustomerKycReviewRequest), nameof(CreateCustomerKycReviewRequest.Notes))]
    [InlineData(typeof(CreateOrganizationRoleRequest), nameof(CreateOrganizationRoleRequest.Code))]
    [InlineData(typeof(CreateOrganizationRoleRequest), nameof(CreateOrganizationRoleRequest.Name))]
    [InlineData(typeof(CreateOrganizationRoleRequest), nameof(CreateOrganizationRoleRequest.Permissions))]
    [InlineData(typeof(CreateCustomerAddressRequest), nameof(CreateCustomerAddressRequest.Line1))]
    [InlineData(typeof(CreateCustomerAddressRequest), nameof(CreateCustomerAddressRequest.Line2))]
    [InlineData(typeof(CreateCustomerAddressRequest), nameof(CreateCustomerAddressRequest.City))]
    [InlineData(typeof(CreateCustomerAddressRequest), nameof(CreateCustomerAddressRequest.District))]
    [InlineData(typeof(CreateCustomerAddressRequest), nameof(CreateCustomerAddressRequest.Region))]
    [InlineData(typeof(CreateCustomerAddressRequest), nameof(CreateCustomerAddressRequest.PostalCode))]
    [InlineData(typeof(CreateCustomerAddressRequest), nameof(CreateCustomerAddressRequest.CountryCode))]
    public void ValidationAttributesAreAttachedToRecordConstructorParameters(
        Type requestType,
        string parameterName)
    {
        var parameter = requestType.GetConstructors().Single()
            .GetParameters()
            .Single(candidate => candidate.Name == parameterName);
        var property = requestType.GetProperty(parameterName);

        Assert.NotEmpty(parameter.GetCustomAttributes<ValidationAttribute>());
        Assert.NotNull(property);
        Assert.Empty(property!.GetCustomAttributes<ValidationAttribute>());
    }
}
