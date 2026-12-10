using Credora.Domain.Loans;

namespace Credora.Api.Contracts;

public sealed record LoanApplicationApprovalResponse(
    Guid Id,
    LoanApprovalDecision Decision,
    Guid ApproverUserId,
    DateTimeOffset DecidedAt,
    string Notes);
