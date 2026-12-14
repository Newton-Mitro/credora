using Credora.Domain.Common;

namespace Credora.Domain.Accounting;

public sealed class JournalVoucher : OrganizationScopedEntity
{
    public Guid? BranchId { get; set; }
    public DateOnly TransactionDate { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? Reference { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public JournalVoucherStatus Status { get; set; } = JournalVoucherStatus.Draft;
    public Guid? ReversalOfPostingId { get; set; }
    public string? ReversalReason { get; set; }
    public ICollection<JournalVoucherLine> Lines { get; set; } = [];
    public JournalPosting? Posting { get; set; }
    public JournalPosting? ReversalOfPosting { get; set; }
}

public sealed class JournalVoucherLine : OrganizationScopedEntity
{
    public Guid JournalVoucherId { get; set; }
    public Guid ChartOfAccountId { get; set; }
    public JournalEntrySide Side { get; set; }
    public decimal Amount { get; set; }
    public string? Description { get; set; }
    public ChartOfAccount? ChartOfAccount { get; set; }
}

public sealed class JournalPosting : OrganizationScopedEntity
{
    public Guid? BranchId { get; set; }
    public Guid JournalVoucherId { get; set; }
    public DateOnly PostingDate { get; set; }
    public DateTimeOffset PostedAt { get; set; }
    public Guid PostedById { get; set; }
    public Guid IdempotencyKey { get; set; }
    public ICollection<JournalLedgerEntry> Entries { get; set; } = [];
    public ICollection<JournalVoucher> ReversalVouchers { get; set; } = [];
}

public sealed class JournalLedgerEntry : OrganizationScopedEntity
{
    public Guid? BranchId { get; set; }
    public Guid JournalPostingId { get; set; }
    public Guid JournalVoucherLineId { get; set; }
    public Guid ChartOfAccountId { get; set; }
    public JournalEntrySide Side { get; set; }
    public decimal Amount { get; set; }
    public string? Description { get; set; }
}

public enum JournalVoucherStatus
{
    Draft,
    Posted
}

public enum JournalEntrySide
{
    Debit,
    Credit
}
