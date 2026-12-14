using System.Text.Json;
using Credora.Domain.Audit;

namespace Credora.Infrastructure.Audit;

public static class AuditChangeJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static string Serialize(IReadOnlyList<AuditChange> changes) =>
        JsonSerializer.Serialize(changes, Options);

    public static IReadOnlyList<AuditChange> Deserialize(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        return JsonSerializer.Deserialize<List<AuditChange>>(json, Options) ?? [];
    }
}
