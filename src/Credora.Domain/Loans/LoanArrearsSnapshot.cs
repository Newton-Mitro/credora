using Credora.Domain.Common;

namespace Credora.Domain.Loans;

public sealed class LoanArrearsSnapshot : OrganizationScopedEntity
{
    public Guid LoanAccountId { get; set; }
    public Guid LoanApplicationId { get; set; }
    public DateOnly SnapshotDate { get; set; }
    public decimal PrincipalOverdue { get; set; }
    public decimal InterestOverdue { get; set; }
    public decimal ChargesOverdue { get; set; }
    public int DaysPastDue { get; set; }
    public string ArrearsBucket { get; set; } = string.Empty;
}
