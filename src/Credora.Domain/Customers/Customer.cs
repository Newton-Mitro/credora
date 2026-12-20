using Credora.Domain.Common;

namespace Credora.Domain.Customers;

public sealed class Customer : OrganizationScopedEntity
{
    public Guid? BranchId { get; set; }
    public CustomerType CustomerType { get; set; }
    public string? OrganizationName { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public string? NationalId { get; set; }
    public string? PassportNumber { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public CustomerStatus Status { get; set; } = CustomerStatus.PendingKyc;

    public void ApplyKycReview(CustomerKycDecision decision, Guid reviewerUserId)
    {
        if (Status == CustomerStatus.Suspended)
        {
            throw new InvalidOperationException("A suspended customer cannot be reviewed for KYC.");
        }
        if (reviewerUserId == Guid.Empty || reviewerUserId == CreatedById)
        {
            throw new InvalidOperationException("The staff member who created the customer cannot review their KYC.");
        }

        Status = decision switch
        {
            CustomerKycDecision.Approved => CustomerStatus.Verified,
            CustomerKycDecision.Rejected => CustomerStatus.Rejected,
            CustomerKycDecision.MoreInformationRequired => CustomerStatus.PendingKyc,
            _ => throw new ArgumentOutOfRangeException(nameof(decision), decision, "KYC decision is invalid.")
        };
    }

    public bool IsEligibleForMembership(DateOnly asOfDate)
    {
        if (CustomerType != CustomerType.Individual ||
            !DateOfBirth.HasValue ||
            asOfDate.Year < 18 ||
            DateOfBirth.Value > asOfDate)
        {
            return false;
        }

        return DateOfBirth.Value <= asOfDate.AddYears(-18);
    }
}

public enum CustomerType
{
    Individual,
    Organization
}

public enum CustomerStatus
{
    PendingKyc,
    Verified,
    Rejected,
    Suspended
}

public enum CustomerKycDecision
{
    Approved,
    Rejected,
    MoreInformationRequired
}
