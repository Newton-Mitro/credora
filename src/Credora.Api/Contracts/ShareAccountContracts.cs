using Credora.Domain.Shares;

namespace Credora.Api.Contracts;

public sealed record ShareAccountResponse(
    Guid Id,
    Guid MemberId,
    string MemberNumber,
    Guid CustomerId,
    string CustomerName,
    Guid ShareProductId,
    string ShareProductName,
    string ShareClass,
    string AccountReference,
    string CurrencyCode,
    decimal CurrentUnits,
    decimal CurrentValue,
    DateTimeOffset OpenedAt);

public sealed record SharePurchaseTransactionResponse(
    Guid Id,
    Guid ShareAccountId,
    string AccountReference,
    Guid MemberId,
    string MemberNumber,
    string CustomerName,
    Guid ShareProductId,
    string ShareProductName,
    Guid TellerSessionId,
    string BranchName,
    DateOnly BusinessDate,
    decimal Units,
    decimal UnitValue,
    decimal Amount,
    string CurrencyCode,
    SharePurchaseStatus Status,
    string Reference,
    string? Notes,
    DateTimeOffset RecordedAt,
    Guid RecordedById,
    DateTimeOffset? ResolvedAt,
    Guid? ResolvedById,
    string? RejectionReason,
    Guid? JournalPostingId);

public sealed record ShareAccountMemberOptionResponse(
    Guid Id,
    Guid CustomerId,
    string MemberNumber,
    string CustomerName);

public sealed record ShareAccountProductOptionResponse(
    Guid Id,
    string Code,
    string Name,
    string ShareClass,
    decimal UnitValue,
    string CurrencyCode,
    decimal? MinimumUnits,
    decimal? MaximumUnits);

public sealed record ShareAccountOpenOptionsResponse(
    IReadOnlyList<ShareAccountMemberOptionResponse> Members,
    IReadOnlyList<ShareAccountProductOptionResponse> Products);

public sealed record SharePurchaseAccountOptionResponse(
    Guid Id,
    string AccountReference,
    Guid MemberId,
    string MemberNumber,
    string CustomerName,
    Guid ShareProductId,
    string ShareProductName,
    string ShareClass,
    decimal UnitValue,
    string CurrencyCode,
    decimal? MinimumUnits,
    decimal? MaximumUnits);

public sealed record SharePurchaseOptionsResponse(
    IReadOnlyList<SharePurchaseAccountOptionResponse> Accounts);

public sealed record CreateShareAccountRequest(
    Guid MemberId,
    Guid ShareProductId);

public sealed record CreateSharePurchaseRequest(
    Guid ShareAccountId,
    Guid TellerSessionId,
    string Units,
    Guid IdempotencyKey,
    string? Notes);

public sealed record RejectSharePurchaseRequest(string Reason);
