using Credora.Domain.Common;

namespace Credora.Domain.Loans;

public sealed class LoanAccount : OrganizationScopedEntity
{
    public Guid LoanApplicationId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid LoanProductId { get; set; }
    public Guid? LoanProductPolicyVersionId { get; set; }
    public Guid? BranchId { get; set; }
    public string AccountReference { get; set; } = string.Empty;
    public string CurrencyCode { get; set; } = string.Empty;
    public decimal DisbursedPrincipal { get; private set; }
    public decimal PrincipalOutstanding { get; private set; }
    public decimal AccruedInterest { get; private set; }
    public decimal OutstandingCharges { get; private set; }
    public LoanAccountStatus Status { get; private set; } = LoanAccountStatus.Active;
    public int Revision { get; private set; }
    public DateTimeOffset OpenedAt { get; set; }
    public Guid OpenedByUserId { get; set; }
    public LoanApplication LoanApplication { get; set; } = null!;
    public ICollection<LoanAccountSubledgerEntry> SubledgerEntries { get; } =
        new List<LoanAccountSubledgerEntry>();

    public decimal TotalOutstanding => PrincipalOutstanding + AccruedInterest + OutstandingCharges;

    public static LoanAccount OpenFromPostedDisbursement(
        LoanApplication application,
        Guid? branchId,
        Guid openedByUserId,
        DateTimeOffset openedAt)
    {
        var disbursement = application.DisbursementRecord;
        if (application.Status != LoanApplicationStatus.DisbursementRecorded ||
            disbursement is null ||
            !disbursement.DisbursementRequestId.HasValue ||
            !disbursement.JournalPostingId.HasValue ||
            !disbursement.TransactionDate.HasValue ||
            disbursement.ApprovedByUserId != openedByUserId ||
            openedByUserId == Guid.Empty ||
            disbursement.Amount <= 0 ||
            decimal.Round(disbursement.Amount, 4) != disbursement.Amount)
        {
            throw new InvalidOperationException(
                "A loan account can only be opened by the checker for a posted disbursement.");
        }
        if (application.LoanAccount is not null)
        {
            throw new InvalidOperationException("This loan application already has a servicing account.");
        }

        var request = application.DisbursementRequests.SingleOrDefault(x =>
            x.Id == disbursement.DisbursementRequestId.Value);
        if (request is null ||
            request.Status != LoanDisbursementRequestStatus.Posted ||
            request.JournalPostingId != disbursement.JournalPostingId ||
            request.RequestedByUserId != disbursement.RecordedByUserId)
        {
            throw new InvalidOperationException(
                "The posted payout request must be loaded before opening its loan account.");
        }

        var accountId = Guid.NewGuid();
        var account = new LoanAccount
        {
            Id = accountId,
            OrganizationId = application.OrganizationId,
            LoanApplicationId = application.Id,
            CustomerId = application.CustomerId,
            LoanProductId = application.LoanProductId,
            LoanProductPolicyVersionId = application.LoanProductPolicyVersionId,
            BranchId = branchId,
            AccountReference = $"LA-{accountId:N}".ToUpperInvariant(),
            CurrencyCode = disbursement.CurrencyCode,
            DisbursedPrincipal = disbursement.Amount,
            PrincipalOutstanding = disbursement.Amount,
            OpenedAt = openedAt,
            OpenedByUserId = openedByUserId
        };
        account.SubledgerEntries.Add(new LoanAccountSubledgerEntry
        {
            OrganizationId = application.OrganizationId,
            LoanAccountId = account.Id,
            LoanApplicationDisbursementRequestId = request.Id,
            IdempotencyKey = request.IdempotencyKey,
            Type = LoanAccountSubledgerEntryType.Disbursement,
            Amount = disbursement.Amount,
            PrincipalDelta = disbursement.Amount,
            CurrencyCode = disbursement.CurrencyCode,
            TransactionDate = disbursement.TransactionDate.Value,
            JournalPostingId = disbursement.JournalPostingId.Value,
            PostedByUserId = openedByUserId,
            PostedAt = openedAt,
            Notes = disbursement.Notes
        });
        return account;
    }
}

public enum LoanAccountStatus
{
    Active,
    Closed
}
