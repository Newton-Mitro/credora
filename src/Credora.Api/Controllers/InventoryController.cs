using Credora.Api.Authorization;
using Credora.Api.Contracts;
using Credora.Application.Abstractions;
using Credora.Domain.Inventory;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Credora.Api.Controllers;

[ApiController]
[Route("api/v1/inventory")]
public sealed class InventoryController(
    CredoraDbContext db,
    IOrganizationContext organization) : ControllerBase
{
    [HttpGet("suppliers")]
    [Authorize(Policy = PermissionCodes.InventoryAccess)]
    public async Task<ActionResult<IReadOnlyList<Supplier>>> Suppliers(CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        return Ok(await db.Suppliers.AsNoTracking().OrderBy(x => x.Name).ToListAsync(cancellationToken));
    }

    [HttpPost("suppliers")]
    [Authorize(Policy = PermissionCodes.InventoryManage)]
    public async Task<ActionResult<Supplier>> CreateSupplier(CreateSupplierRequest request, CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        var code = request.Code.Trim().ToUpperInvariant();
        var name = request.Name.Trim();
        if (code.Length is < 2 or > 30 || name.Length is < 2 or > 200)
            return BadRequest("Supplier code and name are required.");
        if (await db.Suppliers.AnyAsync(x => x.Code == code, cancellationToken))
            return Conflict("A supplier with this code already exists in the organization.");

        var supplier = new Supplier
        {
            OrganizationId = organization.OrganizationId.Value,
            Code = code,
            Name = name,
            ContactName = Normalize(request.ContactName),
            Phone = Normalize(request.Phone),
            Email = Normalize(request.Email),
            Address = Normalize(request.Address)
        };
        db.Suppliers.Add(supplier);
        await db.SaveChangesAsync(cancellationToken);
        return Ok(supplier);
    }

    [HttpGet("locations")]
    [Authorize(Policy = PermissionCodes.InventoryAccess)]
    public async Task<ActionResult<IReadOnlyList<StockLocation>>> Locations(CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        return Ok(await db.StockLocations.AsNoTracking().OrderBy(x => x.Name).ToListAsync(cancellationToken));
    }

    [HttpPost("locations")]
    [Authorize(Policy = PermissionCodes.InventoryManage)]
    public async Task<ActionResult<StockLocation>> CreateLocation(CreateStockLocationRequest request, CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        var code = request.Code.Trim().ToUpperInvariant();
        var name = request.Name.Trim();
        if (code.Length is < 2 or > 30 || name.Length is < 2 or > 200)
            return BadRequest("Location code and name are required.");
        if (await db.StockLocations.AnyAsync(x => x.Code == code, cancellationToken))
            return Conflict("A stock location with this code already exists in the organization.");

        var location = new StockLocation
        {
            OrganizationId = organization.OrganizationId.Value,
            Code = code,
            Name = name,
            Address = Normalize(request.Address)
        };
        db.StockLocations.Add(location);
        await db.SaveChangesAsync(cancellationToken);
        return Ok(location);
    }

    [HttpGet("items")]
    [Authorize(Policy = PermissionCodes.InventoryAccess)]
    public async Task<ActionResult<IReadOnlyList<InventoryItem>>> Items(CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        return Ok(await db.InventoryItems.AsNoTracking().OrderBy(x => x.Name).ToListAsync(cancellationToken));
    }

    [HttpPost("items")]
    [Authorize(Policy = PermissionCodes.InventoryManage)]
    public async Task<ActionResult<InventoryItem>> CreateItem(CreateInventoryItemRequest request, CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        var code = request.Code.Trim().ToUpperInvariant();
        var name = request.Name.Trim();
        var unitCode = request.UnitCode.Trim().ToUpperInvariant();
        if (code.Length is < 2 or > 30 || name.Length is < 2 or > 200 ||
            unitCode.Length is < 1 or > 20 || !Enum.IsDefined(request.ValuationMethod) ||
            !TryDecimal(request.UnitCost, out var unitCost) || unitCost < 0 ||
            !TryDecimal(request.ReorderLevel, out var reorderLevel) || reorderLevel < 0)
            return BadRequest("Enter valid item details, a non-negative unit cost and reorder level.");
        if (await db.InventoryItems.AnyAsync(x => x.Code == code, cancellationToken))
            return Conflict("An inventory item with this code already exists in the organization.");

        var item = new InventoryItem
        {
            OrganizationId = organization.OrganizationId.Value,
            Code = code,
            Name = name,
            UnitCode = unitCode,
            ValuationMethod = request.ValuationMethod,
            UnitCost = unitCost,
            ReorderLevel = reorderLevel
        };
        db.InventoryItems.Add(item);
        await db.SaveChangesAsync(cancellationToken);
        return Ok(item);
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool TryDecimal(string value, out decimal result) =>
        decimal.TryParse(value, out result) &&
        decimal.Round(result, 4) == result &&
        result <= 99999999999999.9999m;
}
