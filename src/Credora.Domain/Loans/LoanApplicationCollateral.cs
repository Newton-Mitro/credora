using Credora.Domain.Common;

namespace Credora.Domain.Loans;

public sealed class LoanApplicationCollateral : OrganizationScopedEntity
{
    public Guid LoanApplicationId { get; set; }
    public Guid? OwnerCustomerId { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public LoanApplicationCollateralSource Source { get; set; } = LoanApplicationCollateralSource.Other;
    public Guid? ShareAccountId { get; set; }
    public Guid? DepositAccountId { get; set; }
    public decimal? PledgedAmount { get; set; }
    public string? PledgedCurrencyCode { get; set; }
    public DateTimeOffset? ReleasedAt { get; set; }
    public Guid? ReleasedByUserId { get; set; }
    public string? ReleaseNotes { get; set; }

    public void Release(Guid releasedByUserId, DateTimeOffset releasedAt, string? notes)
    {
        if (Source == LoanApplicationCollateralSource.Other)
        {
            throw new InvalidOperationException("Only account-backed collateral can have a financial hold.");
        }
        if (ReleasedAt.HasValue)
        {
            throw new InvalidOperationException("This collateral hold has already been released.");
        }
        if (releasedByUserId == Guid.Empty)
        {
            throw new InvalidOperationException("A staff member is required to release a collateral hold.");
        }

        var normalizedNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        if (normalizedNotes is null || normalizedNotes.Length > 1000)
        {
            throw new InvalidOperationException("Release notes are required and cannot exceed 1000 characters.");
        }

        ReleasedAt = releasedAt;
        ReleasedByUserId = releasedByUserId;
        ReleaseNotes = normalizedNotes;
    }
}

public enum LoanApplicationCollateralSource
{
    Other,
    ShareAccount,
    DepositAccount
}
