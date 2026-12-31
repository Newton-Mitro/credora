using Credora.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Credora.Api;

internal static class UserDisplayNameResolver
{
    public static async Task<IReadOnlyDictionary<Guid, string>> LoadAsync(
        CredoraDbContext db,
        IEnumerable<Guid?> userIds,
        CancellationToken cancellationToken)
    {
        var ids = userIds
            .Where(userId => userId.HasValue)
            .Select(userId => userId.GetValueOrDefault())
            .Distinct()
            .ToArray();
        if (ids.Length == 0) return new Dictionary<Guid, string>();

        return await db.Users.AsNoTracking()
            .Where(user => ids.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id, user => user.DisplayName, cancellationToken);
    }
}
