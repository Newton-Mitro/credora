using System.ComponentModel.DataAnnotations;

namespace Credora.Api.Contracts;

public sealed record LoanApplicationRepaymentReceiptConfirmationRequest(
    [param: Required, StringLength(1000, MinimumLength = 1)] string EvidenceNotes);
