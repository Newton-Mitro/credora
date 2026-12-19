using Credora.Api.Authorization;
using Credora.Api.Contracts;
using Credora.Application.Abstractions;
using Credora.Domain.Inventory;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Credora.Domain.Accounting;
using System.Data;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace Credora.Api.Controllers;

[ApiController]
[Route("api/v1/inventory")]
public sealed class InventoryController(
    CredoraDbContext db,
    IOrganizationContext organization,
    ICurrentActorContext actor) : ControllerBase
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

    [HttpGet("fixed-assets")]
    [Authorize(Policy = PermissionCodes.InventoryAccess)]
    public async Task<ActionResult<IReadOnlyList<FixedAssetResponse>>> FixedAssets(
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        var assets = await db.FixedAssets.AsNoTracking()
            .OrderBy(x => x.Code)
            .ToListAsync(cancellationToken);
        return Ok(assets.Select(ToFixedAssetResponse).ToList());
    }

    [HttpPost("fixed-assets")]
    [Authorize(Policy = PermissionCodes.InventoryManage)]
    public async Task<ActionResult<FixedAssetResponse>> CreateFixedAsset(
        CreateFixedAssetRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        var code = request.Code.Trim().ToUpperInvariant();
        var name = request.Name.Trim();
        if (code.Length is < 2 or > 30 ||
            name.Length is < 2 or > 200 ||
            request.UsefulLifeMonths <= 0 ||
            request.PlacedInServiceDate == default ||
            !TryDecimal(request.AcquisitionCost, out var acquisitionCost) ||
            acquisitionCost <= 0 ||
            !TryDecimal(request.SalvageValue, out var salvageValue) ||
            salvageValue < 0 ||
            salvageValue >= acquisitionCost)
        {
            return BadRequest("Enter valid asset details, positive useful life, and acquisition cost above salvage value.");
        }
        if (await db.FixedAssets.AnyAsync(x => x.Code == code, cancellationToken))
            return Conflict("A fixed asset with this code already exists in the organization.");
        if (request.LocationId.HasValue &&
            !await db.StockLocations.AnyAsync(
                x => x.Id == request.LocationId.Value && x.IsActive,
                cancellationToken))
        {
            return Conflict("Select an active stock location.");
        }

        var accountIds = new[]
        {
            request.AssetAccountId,
            request.AccumulatedDepreciationAccountId,
            request.DepreciationExpenseAccountId
        }.Distinct().ToArray();
        var accounts = await db.ChartOfAccounts
            .Where(x => accountIds.Contains(x.Id) && x.IsActive && x.AllowDirectPosting)
            .ToDictionaryAsync(x => x.Id, cancellationToken);
        if (accounts.Count != 3 ||
            accounts[request.AssetAccountId].AccountType != ChartAccountType.Asset ||
            accounts[request.AccumulatedDepreciationAccountId].AccountType != ChartAccountType.Asset ||
            accounts[request.DepreciationExpenseAccountId].AccountType != ChartAccountType.Expense)
        {
            return Conflict("Asset cost and accumulated depreciation must be asset accounts; depreciation expense must be an expense account.");
        }

        var asset = new FixedAsset
        {
            OrganizationId = organization.OrganizationId.Value,
            Code = code,
            Name = name,
            SerialNumber = Normalize(request.SerialNumber),
            LocationId = request.LocationId,
            AssetAccountId = request.AssetAccountId,
            AccumulatedDepreciationAccountId = request.AccumulatedDepreciationAccountId,
            DepreciationExpenseAccountId = request.DepreciationExpenseAccountId,
            AcquisitionCost = acquisitionCost,
            SalvageValue = salvageValue,
            AccumulatedDepreciation = 0m,
            PlacedInServiceDate = request.PlacedInServiceDate,
            UsefulLifeMonths = request.UsefulLifeMonths,
            Status = FixedAssetStatus.Active
        };
        db.FixedAssets.Add(asset);
        await db.SaveChangesAsync(cancellationToken);
        return Ok(ToFixedAssetResponse(asset));
    }

    [HttpPost("fixed-assets/{id:guid}/depreciate")]
    [Authorize(Policy = PermissionCodes.InventoryManage)]
    public async Task<ActionResult<FixedAssetDepreciationRun>> DepreciateFixedAsset(
        Guid id,
        FixedAssetDepreciationRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (request.IdempotencyKey == Guid.Empty ||
            request.DepreciationDate == default)
        {
            return BadRequest("A depreciation date and idempotency key are required.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);
        try
        {
            var asset = await db.FixedAssets
                .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (asset is null) return NotFound();
            if (asset.Status != FixedAssetStatus.Active)
                return Conflict("Only an active fixed asset can be depreciated.");
            if (request.DepreciationDate < asset.PlacedInServiceDate)
                return Conflict("The depreciation date cannot precede the placed-in-service date.");
            if (await db.FixedAssetDepreciationRuns.AnyAsync(
                    x => x.FixedAssetId == id &&
                         x.DepreciationDate == request.DepreciationDate,
                    cancellationToken))
            {
                return Conflict("This fixed asset already has a depreciation run for the date.");
            }
            if (!await db.AccountingPeriods.AnyAsync(
                    period => !period.IsClosed &&
                              period.StartDate <= request.DepreciationDate &&
                              period.EndDate >= request.DepreciationDate,
                    cancellationToken))
            {
                return Conflict("The depreciation date must fall within an open accounting period.");
            }

            var monthlyAmount = decimal.Round(
                (asset.AcquisitionCost - asset.SalvageValue) / asset.UsefulLifeMonths,
                4,
                MidpointRounding.AwayFromZero);
            if (monthlyAmount <= 0)
                return Conflict("The asset does not produce a positive monthly depreciation amount.");
            var remaining = asset.AcquisitionCost - asset.SalvageValue - asset.AccumulatedDepreciation;
            if (remaining <= 0)
                return Conflict("The asset has already reached its salvage value.");
            var amount = decimal.Min(monthlyAmount, remaining);

            var accounts = await db.ChartOfAccounts
                .Where(x =>
                    (x.Id == asset.AccumulatedDepreciationAccountId ||
                     x.Id == asset.DepreciationExpenseAccountId) &&
                    x.IsActive &&
                    x.AllowDirectPosting)
                .ToDictionaryAsync(x => x.Id, cancellationToken);
            if (accounts.Count != 2)
                return Conflict("Accumulated depreciation and depreciation expense accounts must remain active and posting-enabled.");

            var voucherId = Guid.NewGuid();
            var postingId = Guid.NewGuid();
            var description = $"Depreciation for fixed asset {asset.Code}";
            var lines = new[]
            {
                new JournalVoucherLine
                {
                    Id = Guid.NewGuid(),
                    OrganizationId = asset.OrganizationId,
                    JournalVoucherId = voucherId,
                    ChartOfAccountId = asset.DepreciationExpenseAccountId,
                    Side = JournalEntrySide.Debit,
                    Amount = amount,
                    Description = description
                },
                new JournalVoucherLine
                {
                    Id = Guid.NewGuid(),
                    OrganizationId = asset.OrganizationId,
                    JournalVoucherId = voucherId,
                    ChartOfAccountId = asset.AccumulatedDepreciationAccountId,
                    Side = JournalEntrySide.Credit,
                    Amount = amount,
                    Description = description
                }
            };
            var voucher = new JournalVoucher
            {
                Id = voucherId,
                OrganizationId = asset.OrganizationId,
                BranchId = null,
                TransactionDate = request.DepreciationDate,
                Description = description,
                Reference = $"DEP-{asset.Code}-{request.DepreciationDate:yyyyMM}",
                CurrencyCode = "BDT",
                Status = JournalVoucherStatus.Posted,
                CreatedById = Guid.Empty,
                Lines = lines
            };
            var postedByUserId = actor.UserId ?? throw new InvalidOperationException("A current actor is required.");
            voucher.CreatedById = postedByUserId;
            var posting = new JournalPosting
            {
                Id = postingId,
                OrganizationId = asset.OrganizationId,
                JournalVoucherId = voucherId,
                PostingDate = request.DepreciationDate,
                PostedAt = DateTimeOffset.UtcNow,
                PostedById = postedByUserId,
                IdempotencyKey = request.IdempotencyKey,
                Entries = lines.Select(line => new JournalLedgerEntry
                {
                    OrganizationId = asset.OrganizationId,
                    JournalPostingId = postingId,
                    JournalVoucherLineId = line.Id,
                    ChartOfAccountId = line.ChartOfAccountId,
                    Side = line.Side,
                    Amount = line.Amount,
                    Description = line.Description
                }).ToList()
            };
            voucher.Posting = posting;
            var run = new FixedAssetDepreciationRun
            {
                OrganizationId = asset.OrganizationId,
                FixedAssetId = asset.Id,
                DepreciationDate = request.DepreciationDate,
                Amount = amount,
                IdempotencyKey = request.IdempotencyKey,
                Status = FixedAssetDepreciationStatus.Posted,
                JournalPostingId = postingId,
                RecordedByUserId = postedByUserId,
                RecordedAt = posting.PostedAt
            };
            asset.AccumulatedDepreciation = decimal.Round(asset.AccumulatedDepreciation + amount, 4);
            db.JournalVouchers.Add(voucher);
            db.FixedAssetDepreciationRuns.Add(run);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Ok(run);
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(exception.Message);
        }
        catch (DbUpdateException)
        {
            return Conflict("The depreciation run could not be posted. Retry with the same idempotency key.");
        }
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

    private static FixedAssetResponse ToFixedAssetResponse(FixedAsset asset) =>
        new(
            asset.Id,
            asset.Code,
            asset.Name,
            asset.SerialNumber,
            asset.LocationId,
            asset.AssetAccountId,
            asset.AccumulatedDepreciationAccountId,
            asset.DepreciationExpenseAccountId,
            FormatAmount(asset.AcquisitionCost),
            FormatAmount(asset.SalvageValue),
            FormatAmount(asset.AccumulatedDepreciation),
            asset.PlacedInServiceDate,
            asset.UsefulLifeMonths,
            asset.Status);

    private static string FormatAmount(decimal amount) =>
        amount.ToString("0.0####", System.Globalization.CultureInfo.InvariantCulture);
}
