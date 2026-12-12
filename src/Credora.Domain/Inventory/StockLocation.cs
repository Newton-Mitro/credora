using Credora.Domain.Common;

namespace Credora.Domain.Inventory;

public sealed class StockLocation : OrganizationScopedEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Address { get; set; }
    public bool IsActive { get; set; } = true;
}
