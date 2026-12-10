using System.ComponentModel.DataAnnotations;

namespace Credora.Api.Contracts;

public sealed record LoanApplicationGuarantorRequest(
    Guid GuarantorCustomerId,
    [param: Required, StringLength(100, MinimumLength = 1)] string Relationship,
    [param: StringLength(1000)] string? Notes);
