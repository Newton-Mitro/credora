using Credora.Domain.Common;

namespace Credora.Domain.HR;

public enum PayrollRunStatus
{
    Draft,
    Submitted,
    Approved,
    Rejected,
    Posted
}

public sealed class PayrollRun : OrganizationScopedEntity
{
    public Guid? BranchId { get; set; }
    public string Reference { get; set; } = string.Empty;
    public string? CurrencyCode { get; set; }
    public DateOnly PeriodStart { get; set; }
    public DateOnly PeriodEnd { get; set; }
    public PayrollRunStatus Status { get; set; } = PayrollRunStatus.Draft;
    public string CalculationBasisVersion { get; set; } = "legacy";
    public decimal GrossPay { get; set; }
    public decimal Deductions { get; set; }
    public decimal NetPay { get; set; }
    public Guid? SubmittedById { get; set; }
    public DateTimeOffset? SubmittedAt { get; set; }
    public Guid? ResolvedById { get; set; }
    public DateTimeOffset? ResolvedAt { get; set; }
    public string? ResolutionNotes { get; set; }
    public Guid IdempotencyKey { get; set; }
}
