using System.Globalization;
using Credora.Domain.Audit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Credora.Infrastructure.Audit;

public sealed class AuditChangeRecorder
{
    private readonly List<AuditChange> changes = [];

    public string? GetChangesJson() =>
        changes.Count == 0 ? null : AuditChangeJson.Serialize(changes);

    public void Capture(IEnumerable<EntityEntry> entries)
    {
        foreach (var entry in entries)
        {
            if (entry.Entity is AuditEvent ||
                entry.State is EntityState.Unchanged or EntityState.Detached)
            {
                continue;
            }

            var operation = entry.State switch
            {
                EntityState.Added => "Create",
                EntityState.Modified => "Update",
                EntityState.Deleted => "Delete",
                _ => "Change"
            };
            var fields = entry.State == EntityState.Modified
                ? entry.Properties.Where(x => x.IsModified)
                : entry.Properties;

            var fieldChanges = fields
                .Where(x => !IsAuditMetadata(x.Metadata.Name))
                .Select(x => CreateFieldChange(entry, x))
                .ToList();

            if (fieldChanges.Count == 0)
            {
                continue;
            }

            changes.Add(new AuditChange(
                entry.Metadata.ClrType.Name,
                GetEntityId(entry),
                operation,
                fieldChanges));
        }
    }

    private static AuditFieldChange CreateFieldChange(EntityEntry entry, PropertyEntry property)
    {
        var hasOldValue = entry.State != EntityState.Added;
        var hasNewValue = entry.State != EntityState.Deleted;
        var oldValue = hasOldValue ? FormatValue(property.OriginalValue) : null;
        var newValue = hasNewValue ? FormatValue(property.CurrentValue) : null;

        if (IsSensitive(property.Metadata.Name))
        {
            oldValue = oldValue is null ? null : "[REDACTED]";
            newValue = newValue is null ? null : "[REDACTED]";
        }

        return new AuditFieldChange(
            property.Metadata.Name,
            hasOldValue,
            oldValue,
            hasNewValue,
            newValue);
    }

    private static string? GetEntityId(EntityEntry entry)
    {
        var key = entry.Metadata.FindPrimaryKey();
        if (key is null)
        {
            return null;
        }

        var value = entry.State == EntityState.Added
            ? entry.Property(key.Properties[0].Name).CurrentValue
            : entry.Property(key.Properties[0].Name).OriginalValue;
        return value?.ToString();
    }

    private static string? FormatValue(object? value) =>
        value switch
        {
            null => null,
            string text => text,
            DateTimeOffset timestamp => timestamp.ToString("O", CultureInfo.InvariantCulture),
            DateTime timestamp => timestamp.ToString("O", CultureInfo.InvariantCulture),
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString()
        };

    private static bool IsAuditMetadata(string propertyName) =>
        propertyName is "Id" or "CreatedAt" or "CreatedById" or
            "UpdatedAt" or "UpdatedById" or "OrganizationId";

    private static bool IsSensitive(string propertyName)
    {
        var normalized = propertyName.Replace("_", string.Empty)
            .Replace("-", string.Empty);
        return normalized.Contains("password", StringComparison.OrdinalIgnoreCase) ||
               normalized.Contains("secret", StringComparison.OrdinalIgnoreCase) ||
               normalized.Contains("token", StringComparison.OrdinalIgnoreCase) ||
               normalized.Contains("otp", StringComparison.OrdinalIgnoreCase) ||
               normalized.Contains("pin", StringComparison.OrdinalIgnoreCase) ||
               normalized.Contains("privatekey", StringComparison.OrdinalIgnoreCase);
    }
}
