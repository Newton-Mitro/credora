using Credora.Domain.Common;

namespace Credora.Domain.Customers;

public sealed class CustomerActivity : OrganizationScopedEntity
{
    public Guid CustomerId { get; set; }
    public CustomerActivityType ActivityType { get; set; }
}

public enum CustomerActivityType
{
    CustomerProfileCreated,
    CustomerAddressAdded,
    CustomerRelatedPartyAdded,
    CustomerProfileUpdated,
    CustomerAddressUpdated,
    CustomerRelatedPartyUpdated,
    KycReviewApproved,
    KycReviewRejected,
    KycReviewMoreInformationRequested,
    CustomerDocumentUploaded,
    CustomerDocumentDownloaded,
    MembershipApplicationDraftCreated,
    MembershipApplicationSubmitted,
    MembershipApplicationApproved,
    MembershipApplicationRejected
}
