using System.ComponentModel.DataAnnotations;
using Credora.Domain.Deposits;

namespace Credora.Api.Contracts;

public sealed record DepositAccountOpeningDecisionRequest(
    [param: Required, EnumDataType(typeof(DepositAccountDecision))] DepositAccountDecision? Decision,
    [param: Required, StringLength(1000, MinimumLength = 1)] string Notes);
