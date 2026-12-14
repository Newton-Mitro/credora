namespace Credora.Domain.Audit;

public sealed record AuditChange(
    string EntityType,
    string? EntityId,
    string Operation,
    IReadOnlyList<AuditFieldChange> Fields);

public sealed record AuditFieldChange(
    string Field,
    bool HasOldValue,
    string? OldValue,
    bool HasNewValue,
    string? NewValue);
