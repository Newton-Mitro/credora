using Credora.Domain.Customers;

namespace Credora.Api.Contracts;

public sealed record CustomerActivityResponse(
    Guid Id,
    Guid CustomerId,
    CustomerActivityType ActivityType,
    DateTimeOffset OccurredAt,
    Guid? ActorUserId,
    string? ActorName);
