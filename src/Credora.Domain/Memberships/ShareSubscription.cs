using Credora.Domain.Common;
using Credora.Domain.Shares;

namespace Credora.Domain.Memberships;

public sealed class ShareSubscription : OrganizationScopedEntity
{
    public Guid MembershipApplicationId { get; private set; }
    public Guid ShareProductId { get; private set; }
    public Guid ShareProductPolicyVersionId { get; private set; }
    public decimal Units { get; private set; }
    public decimal UnitValue { get; private set; }
    public decimal TotalValue { get; private set; }
    public string CurrencyCode { get; private set; } = string.Empty;
    public ShareSubscriptionStatus Status { get; private set; } = ShareSubscriptionStatus.PendingApproval;
    public Guid RequestedByUserId { get; private set; }
    public Guid? DecidedByUserId { get; private set; }
    public DateTimeOffset? DecidedAt { get; private set; }
    public string? DecisionNotes { get; private set; }
    public int Revision { get; private set; }
    public ShareProduct? ShareProduct { get; private set; }
    public ShareProductPolicyVersion? ShareProductPolicyVersion { get; private set; }
    public ShareSubscriptionDecisionRecord? DecisionRecord { get; private set; }

    private ShareSubscription()
    {
    }

    public static ShareSubscription Request(
        Guid organizationId,
        Guid membershipApplicationId,
        ShareProduct product,
        ShareProductPolicyVersion policyVersion,
        decimal units,
        Guid requestedByUserId,
        DateTimeOffset requestedAt,
        decimal existingProductUnits = 0m)
    {
        if (units <= 0 || decimal.Round(units, 4) != units)
        {
            throw new InvalidOperationException("Share subscription units must be positive with at most four decimal places.");
        }
        if (existingProductUnits < 0 || decimal.Round(existingProductUnits, 4) != existingProductUnits)
        {
            throw new InvalidOperationException("Existing subscription units are invalid.");
        }
        if (policyVersion.ShareProductId != product.Id ||
            policyVersion.OrganizationId != organizationId ||
            product.OrganizationId != organizationId)
        {
            throw new InvalidOperationException("The share product policy does not belong to the active organization and product.");
        }
        if (policyVersion.MinimumSubscriptionUnits.HasValue &&
            units < policyVersion.MinimumSubscriptionUnits.Value)
        {
            throw new InvalidOperationException("The subscription is below the configured minimum units.");
        }
        if (policyVersion.MaximumSubscriptionUnits is decimal maximum &&
            (existingProductUnits > maximum || units > maximum - existingProductUnits))
        {
            throw new InvalidOperationException("The subscription exceeds the configured maximum units for this product.");
        }
        if (requestedByUserId == Guid.Empty)
        {
            throw new InvalidOperationException("A requesting user is required.");
        }
        if (product.CurrencyCode.Length != 3 || policyVersion.UnitValue <= 0)
        {
            throw new InvalidOperationException("The share product's currency and unit value must be valid.");
        }

        const decimal maximumAmount = 99_999_999_999_999.9999m;
        if (units > maximumAmount / policyVersion.UnitValue)
        {
            throw new InvalidOperationException("The subscription value exceeds the supported amount.");
        }

        return new ShareSubscription
        {
            OrganizationId = organizationId,
            MembershipApplicationId = membershipApplicationId,
            ShareProductId = product.Id,
            ShareProductPolicyVersionId = policyVersion.Id,
            Units = units,
            UnitValue = policyVersion.UnitValue,
            TotalValue = units * policyVersion.UnitValue,
            CurrencyCode = product.CurrencyCode,
            RequestedByUserId = requestedByUserId,
            CreatedById = requestedByUserId,
            CreatedAt = requestedAt
        };
    }

    public ShareSubscriptionDecisionRecord Decide(
        ShareSubscriptionDecision decision,
        Guid decidedByUserId,
        DateTimeOffset decidedAt,
        string? notes)
    {
        if (Status != ShareSubscriptionStatus.PendingApproval)
        {
            throw new InvalidOperationException("Only a pending share subscription can be decided.");
        }
        if (!Enum.IsDefined(decision))
        {
            throw new InvalidOperationException("The share subscription decision is invalid.");
        }
        if (decidedByUserId == Guid.Empty)
        {
            throw new InvalidOperationException("A deciding user is required.");
        }
        if (decidedByUserId == RequestedByUserId)
        {
            throw new InvalidOperationException("The subscription requester cannot approve or reject their own request.");
        }

        var normalizedNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        if (normalizedNotes is null)
        {
            throw new InvalidOperationException("Decision notes are required.");
        }
        if (normalizedNotes.Length > 1000)
        {
            throw new InvalidOperationException("Decision notes cannot exceed 1000 characters.");
        }

        Status = decision == ShareSubscriptionDecision.Approved
            ? ShareSubscriptionStatus.Approved
            : ShareSubscriptionStatus.Rejected;
        DecidedByUserId = decidedByUserId;
        DecidedAt = decidedAt;
        DecisionNotes = normalizedNotes;
        Revision++;

        return new ShareSubscriptionDecisionRecord
        {
            OrganizationId = OrganizationId,
            ShareSubscriptionId = Id,
            Decision = decision,
            DecidedByUserId = decidedByUserId,
            DecidedAt = decidedAt,
            Notes = normalizedNotes
        };
    }
}

public enum ShareSubscriptionStatus
{
    PendingApproval,
    Approved,
    Rejected
}

public enum ShareSubscriptionDecision
{
    Approved,
    Rejected
}
