using Credora.Domain.Loans;

namespace Credora.Api.Contracts;

public sealed record LoanApplicationResponse(
    Guid Id,
    Guid CustomerId,
    Guid LoanProductId,
    Guid? LoanProductPolicyVersionId,
    string ApplicationNumber,
    decimal RequestedAmount,
    string CurrencyCode,
    string? Purpose,
    LoanApplicationStatus Status,
    DateTimeOffset? SubmittedAt,
    Guid? SubmittedByUserId,
    int Revision,
    IReadOnlyList<LoanEligibilityAssessmentResponse> EligibilityAssessments,
    IReadOnlyList<LoanApplicationApprovalResponse> ApprovalHistory,
    IReadOnlyList<LoanApplicationGuarantorResponse> Guarantors,
    IReadOnlyList<LoanApplicationCollateralResponse> Collateral,
    LoanApplicationSanctionResponse? Sanction,
    IReadOnlyList<LoanApplicationDisbursementRequestResponse> DisbursementRequests,
    LoanApplicationDisbursementRecordResponse? DisbursementRecord,
    LoanApplicationRepaymentScheduleResponse? RepaymentSchedule,
    IReadOnlyList<LoanApplicationRestructuringRequestResponse> RestructuringRequests,
    DateTimeOffset CreatedAt,
    Guid? BranchId = null,
    LoanAccountResponse? LoanAccount = null,
    LoanProductPolicyVersionResponse? EffectivePolicy = null,
    IReadOnlyList<LoanApplicationRepaymentReversalResponse>? RepaymentReversals = null,
    IReadOnlyList<LoanChargeReversalResponse>? ChargeReversals = null,
    IReadOnlyDictionary<Guid, string>? UserDisplayNames = null);
