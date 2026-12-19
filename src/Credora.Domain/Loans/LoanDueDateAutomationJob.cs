using Credora.Domain.Common;

namespace Credora.Domain.Loans;

public sealed class LoanDueDateAutomationJob : OrganizationScopedEntity
{
    public Guid LoanAccountId { get; set; }
    public Guid RepaymentInstallmentId { get; set; }
    public LoanDueDateAutomationAction Action { get; set; }
    public LoanDueDateAutomationStatus Status { get; set; } =
        LoanDueDateAutomationStatus.Pending;
    public int AttemptCount { get; set; }
    public DateTimeOffset? NextAttemptAt { get; set; }
    public DateTimeOffset? ProcessingStartedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public string? LastError { get; set; }
    public Guid IdempotencyKey { get; set; }
    public Guid? JournalPostingId { get; set; }
}

public enum LoanDueDateAutomationAction
{
    InterestAccrual,
    LateFeeAssessment
}

public enum LoanDueDateAutomationStatus
{
    Pending,
    Processing,
    Succeeded,
    Failed,
    Cancelled
}
