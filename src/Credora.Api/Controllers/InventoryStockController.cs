using System.Data;
using Credora.Api.Authorization;
using Credora.Api;
using Credora.Api.Contracts;
using Credora.Application.Abstractions;
using Credora.Domain.Inventory;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Credora.Domain.Accounting;

namespace Credora.Api.Controllers;

[ApiController]
[Route("api/v1/inventory")]
public sealed class InventoryStockController(
    CredoraDbContext db,
    IOrganizationContext organization,
    ICurrentActorContext actor) : ControllerBase
{
    [HttpGet("stock-movements/paged")]
    [Authorize(Policy = PermissionCodes.InventoryAccess)]
    public async Task<ActionResult<PagedResponse<InventoryStockMovementResponse>>> GetMovements(
        [FromQuery] PaginationQuery pagination,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!pagination.IsValid) return BadRequest(PaginationQuery.InvalidMessage);

        var query = MovementQuery();
        var totalCount = await query.CountAsync(cancellationToken);
        var movements = await query
            .OrderByDescending(x => x.RequestedAt)
            .ThenBy(x => x.Id)
            .Skip((int)pagination.Offset)
            .Take(pagination.PageSize)
            .ToListAsync(cancellationToken);
        return Ok(new PagedResponse<InventoryStockMovementResponse>(
            await ToResponsesAsync(movements, cancellationToken),
            pagination.Page,
            pagination.PageSize,
            totalCount));
    }

    [HttpGet("stock-balances/paged")]
    [Authorize(Policy = PermissionCodes.InventoryAccess)]
    public async Task<ActionResult<PagedResponse<InventoryStockBalanceResponse>>> GetBalances(
        [FromQuery] PaginationQuery pagination,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!pagination.IsValid) return BadRequest(PaginationQuery.InvalidMessage);

        var balances = await LoadBalancesAsync(null, cancellationToken);
        var positiveBalances = balances.Where(x => x.Value > 0m).ToList();
        var itemIds = positiveBalances.Select(x => x.Key.ItemId).Distinct().ToArray();
        var locationIds = positiveBalances.Select(x => x.Key.LocationId).Distinct().ToArray();
        var items = await db.InventoryItems.AsNoTracking()
            .Where(x => itemIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, cancellationToken);
        var locations = await db.StockLocations.AsNoTracking()
            .Where(x => locationIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, cancellationToken);

        var rows = positiveBalances
            .Where(x => items.ContainsKey(x.Key.ItemId) && locations.ContainsKey(x.Key.LocationId))
            .Select(x =>
            {
                var item = items[x.Key.ItemId];
                var location = locations[x.Key.LocationId];
                return new InventoryStockBalanceResponse(
                    item.Id,
                    item.Code,
                    item.Name,
                    item.UnitCode,
                    location.Id,
                    location.Code,
                    location.Name,
                    InventoryQuantity.Format(x.Value));
            })
            .OrderBy(x => x.ItemCode)
            .ThenBy(x => x.LocationCode)
            .ToList();

        return Ok(new PagedResponse<InventoryStockBalanceResponse>(
            rows.Skip((int)pagination.Offset).Take(pagination.PageSize).ToList(),
            pagination.Page,
            pagination.PageSize,
            rows.Count));
    }

    [HttpPost("stock-movements")]
    [Authorize(Policy = PermissionCodes.InventoryStockMovementRecord)]
    public async Task<ActionResult<InventoryStockMovementResponse>> CreateMovement(
        CreateInventoryStockMovementRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (request.IdempotencyKey == Guid.Empty ||
            request.InventoryItemId == Guid.Empty ||
            !Enum.IsDefined(request.Type) ||
            !InventoryQuantity.TryParse(request.Quantity, out var quantity) ||
            quantity <= 0m)
        {
            return BadRequest("Enter a valid item, movement type, idempotency key, and positive quantity with at most four decimal places.");
        }

        var externalReference = NormalizeOptional(request.ExternalReference);
        var notes = NormalizeOptional(request.Notes);
        if (externalReference?.Length > 200 || notes?.Length > 500)
            return BadRequest("External reference and notes exceed their maximum lengths.");
        if (!HasValidReferences(request, out var referenceError))
            return BadRequest(referenceError);
        if ((request.Type is InventoryStockMovementType.AdjustmentIncrease or InventoryStockMovementType.AdjustmentDecrease) &&
            notes is null)
            return BadRequest("A reason is required for stock adjustments.");

        var item = await db.InventoryItems.SingleOrDefaultAsync(
            x => x.Id == request.InventoryItemId && x.IsActive,
            cancellationToken);
        if (item is null) return BadRequest("Select an active inventory item in this organization.");
        if (request.SourceLocationId.HasValue &&
            !await db.StockLocations.AnyAsync(
                x => x.Id == request.SourceLocationId.Value && x.IsActive,
                cancellationToken))
            return BadRequest("Select an active source location in this organization.");
        if (request.DestinationLocationId.HasValue &&
            !await db.StockLocations.AnyAsync(
                x => x.Id == request.DestinationLocationId.Value && x.IsActive,
                cancellationToken))
            return BadRequest("Select an active destination location in this organization.");
        if (request.SupplierId.HasValue &&
            !await db.Suppliers.AnyAsync(
                x => x.Id == request.SupplierId.Value && x.IsActive,
                cancellationToken))
            return BadRequest("Select an active supplier in this organization.");

        var existing = await MovementQuery().SingleOrDefaultAsync(
            x => x.IdempotencyKey == request.IdempotencyKey,
            cancellationToken);
        if (existing is not null)
        {
            if (existing.RequestedById == actor.UserId.Value &&
                existing.InventoryItemId == request.InventoryItemId &&
                existing.Type == request.Type &&
                existing.SourceLocationId == request.SourceLocationId &&
                existing.DestinationLocationId == request.DestinationLocationId &&
                existing.SupplierId == request.SupplierId &&
                existing.PurchaseOrderLineId == request.PurchaseOrderLineId &&
                existing.Quantity == quantity &&
                existing.ExternalReference == externalReference &&
                existing.Notes == notes)
                return Ok(await ToResponseAsync(existing, cancellationToken));
            return Conflict("This stock movement request key has already been used.");
        }

        if (request.PurchaseOrderLineId.HasValue)
        {
            if (request.Type != InventoryStockMovementType.SupplierReceipt)
                return BadRequest("A purchase order line can only be used for a supplier receipt.");
            return await CreatePurchaseOrderReceiptAsync(
                request,
                quantity,
                externalReference,
                notes,
                cancellationToken);
        }

        var movement = new InventoryStockMovement
        {
            OrganizationId = organization.OrganizationId.Value,
            InventoryItemId = request.InventoryItemId,
            Type = request.Type,
            SourceLocationId = request.SourceLocationId,
            DestinationLocationId = request.DestinationLocationId,
            SupplierId = request.SupplierId,
            PurchaseOrderLineId = null,
            Quantity = quantity,
            UnitCost = item.UnitCost,
            ValuationAmount = decimal.Round(item.UnitCost * quantity, 4),
            IdempotencyKey = request.IdempotencyKey,
            Reference = $"STK-{Guid.NewGuid():N}".ToUpperInvariant(),
            ExternalReference = externalReference,
            Notes = notes,
            RequestedById = actor.UserId.Value,
            RequestedAt = DateTimeOffset.UtcNow
        };
        db.InventoryStockMovements.Add(movement);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            return Conflict("The stock movement could not be recorded. Retry with the same idempotency key or inspect the movement reference.");
        }

        await db.Entry(movement).Reference(x => x.Item).LoadAsync(cancellationToken);
        await db.Entry(movement).Reference(x => x.SourceLocation).LoadAsync(cancellationToken);
        await db.Entry(movement).Reference(x => x.DestinationLocation).LoadAsync(cancellationToken);
        await db.Entry(movement).Reference(x => x.Supplier).LoadAsync(cancellationToken);
        return Ok(await ToResponseAsync(movement, cancellationToken));
    }

    private async Task<ActionResult<InventoryStockMovementResponse>> CreatePurchaseOrderReceiptAsync(
        CreateInventoryStockMovementRequest request,
        decimal quantity,
        string? externalReference,
        string? notes,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);
        var line = await db.InventoryPurchaseOrderLines
            .Include(x => x.PurchaseOrder)
            .SingleOrDefaultAsync(x => x.Id == request.PurchaseOrderLineId, cancellationToken);
        if (line?.PurchaseOrder?.Status != InventoryPurchaseOrderStatus.Approved ||
            line.PurchaseOrder.SupplierId != request.SupplierId ||
            line.InventoryItemId != request.InventoryItemId)
            return Conflict("Select an open line from an approved purchase order for this supplier and item.");

        var reserved = await db.InventoryStockMovements.AsNoTracking()
            .Where(x => x.PurchaseOrderLineId == line.Id &&
                        x.Status != InventoryStockMovementStatus.Rejected)
            .SumAsync(x => (decimal?)x.Quantity, cancellationToken) ?? 0m;
        if (reserved + quantity > line.Quantity)
            return Conflict("The receipt quantity exceeds the remaining purchase order quantity.");

        var movement = new InventoryStockMovement
        {
            OrganizationId = organization.OrganizationId!.Value,
            InventoryItemId = request.InventoryItemId,
            Type = request.Type,
            SourceLocationId = request.SourceLocationId,
            DestinationLocationId = request.DestinationLocationId,
            SupplierId = request.SupplierId,
            PurchaseOrderLineId = line.Id,
            Quantity = quantity,
            IdempotencyKey = request.IdempotencyKey,
            Reference = $"STK-{Guid.NewGuid():N}".ToUpperInvariant(),
            ExternalReference = externalReference,
            Notes = notes,
            RequestedById = actor.UserId!.Value,
            RequestedAt = DateTimeOffset.UtcNow
        };
        db.InventoryStockMovements.Add(movement);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (Exception exception) when (IsSerializationFailure(exception))
        {
            return Conflict("Receipt quantities changed concurrently. Reload the purchase order and try again.");
        }
        catch (DbUpdateException)
        {
            return Conflict("The stock movement could not be recorded. Retry with the same idempotency key or inspect the movement reference.");
        }

        await db.Entry(movement).Reference(x => x.Item).LoadAsync(cancellationToken);
        await db.Entry(movement).Reference(x => x.DestinationLocation).LoadAsync(cancellationToken);
        await db.Entry(movement).Reference(x => x.Supplier).LoadAsync(cancellationToken);
        await db.Entry(movement).Reference(x => x.PurchaseOrderLine).Query()
            .Include(x => x.PurchaseOrder).LoadAsync(cancellationToken);
        return Ok(await ToResponseAsync(movement, cancellationToken));
    }

    [HttpPost("stock-movements/{id:guid}/approve")]
    [Authorize(Policy = PermissionCodes.InventoryStockMovementApprove)]
    public async Task<ActionResult<InventoryStockMovementResponse>> ApproveMovement(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (!actor.UserId.HasValue) return Unauthorized();
        await using var transaction = await db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);
        try
        {
            var movement = await TrackedMovementQuery().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (movement is null) return NotFound();
            if (movement.Status != InventoryStockMovementStatus.PendingApproval)
                return Conflict("Only a pending stock movement can be approved.");
            if (movement.RequestedById == actor.UserId.Value)
                return Conflict("A different staff member must approve the stock movement.");
            if (!await db.InventoryItems.AnyAsync(
                    x => x.Id == movement.InventoryItemId && x.IsActive,
                    cancellationToken))
                return Conflict("The inventory item is no longer active.");
            if (movement.SourceLocationId.HasValue &&
                !await db.StockLocations.AnyAsync(
                    x => x.Id == movement.SourceLocationId.Value && x.IsActive,
                    cancellationToken))
                return Conflict("The source location is no longer active.");
            if (movement.DestinationLocationId.HasValue &&
                !await db.StockLocations.AnyAsync(
                    x => x.Id == movement.DestinationLocationId.Value && x.IsActive,
                    cancellationToken))
                return Conflict("The destination location is no longer active.");
            if (movement.SupplierId.HasValue &&
                !await db.Suppliers.AnyAsync(
                    x => x.Id == movement.SupplierId.Value && x.IsActive,
                    cancellationToken))
                return Conflict("The supplier is no longer active.");
            if (movement.PurchaseOrderLineId.HasValue)
            {
                var line = await db.InventoryPurchaseOrderLines
                    .Include(x => x.PurchaseOrder)
                    .SingleOrDefaultAsync(x => x.Id == movement.PurchaseOrderLineId.Value, cancellationToken);
                if (line?.PurchaseOrder?.Status != InventoryPurchaseOrderStatus.Approved)
                    return Conflict("The related purchase order is no longer approved.");
                var reserved = await db.InventoryStockMovements.AsNoTracking()
                    .Where(x => x.PurchaseOrderLineId == line.Id &&
                                x.Status != InventoryStockMovementStatus.Rejected)
                    .SumAsync(x => (decimal?)x.Quantity, cancellationToken) ?? 0m;
                if (reserved > line.Quantity)
                    return Conflict("The receipt quantity exceeds the remaining purchase order quantity.");
            }

            var balances = await LoadBalancesAsync(movement.InventoryItemId, cancellationToken);
            var validationError = InventoryStockBalanceCalculator.ValidateCanPost(movement, balances);
            if (validationError is not null) return Conflict(validationError);

            var inventoryAccount = await db.ChartOfAccounts.SingleOrDefaultAsync(
                x => x.Code == "1510" && x.AccountType == ChartAccountType.Asset &&
                     x.IsActive && x.AllowDirectPosting,
                cancellationToken);
            var payableAccount = await db.ChartOfAccounts.SingleOrDefaultAsync(
                x => x.Code == "2200" && x.AccountType == ChartAccountType.Liability &&
                     x.IsActive && x.AllowDirectPosting,
                cancellationToken);
            var consumptionAccount = await db.ChartOfAccounts.SingleOrDefaultAsync(
                x => x.Code == "5700" && x.AccountType == ChartAccountType.Expense &&
                     x.IsActive && x.AllowDirectPosting,
                cancellationToken);
            if (inventoryAccount is null ||
                (movement.Type == InventoryStockMovementType.SupplierReceipt && payableAccount is null) ||
                (movement.Type is InventoryStockMovementType.Issue or
                                  InventoryStockMovementType.AdjustmentDecrease or
                                  InventoryStockMovementType.SupplierReturn &&
                 consumptionAccount is null))
            {
                return Conflict("Configure inventory valuation accounts before posting stock movements.");
            }
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            if (!await db.AccountingPeriods.AnyAsync(
                    period => !period.IsClosed &&
                              period.StartDate <= today &&
                              period.EndDate >= today,
                    cancellationToken))
            {
                return Conflict("The stock movement date must fall within an open accounting period.");
            }

            movement.Approve(actor.UserId.Value, DateTimeOffset.UtcNow);
            if (movement.ValuationAmount > 0 &&
                movement.Type == InventoryStockMovementType.SupplierReceipt)
            {
                var voucherId = Guid.NewGuid();
                var postingId = Guid.NewGuid();
                var description = $"Inventory receipt {movement.Reference}";
                var lines = new[]
                {
                    new JournalVoucherLine
                    {
                        Id = Guid.NewGuid(),
                        OrganizationId = movement.OrganizationId,
                        JournalVoucherId = voucherId,
                        ChartOfAccountId = inventoryAccount.Id,
                        Side = JournalEntrySide.Debit,
                        Amount = movement.ValuationAmount,
                        Description = description
                    },
                    new JournalVoucherLine
                    {
                        Id = Guid.NewGuid(),
                        OrganizationId = movement.OrganizationId,
                        JournalVoucherId = voucherId,
                        ChartOfAccountId = payableAccount!.Id,
                        Side = JournalEntrySide.Credit,
                        Amount = movement.ValuationAmount,
                        Description = description
                    }
                };
                var voucher = new JournalVoucher
                {
                    Id = voucherId,
                    OrganizationId = movement.OrganizationId,
                    BranchId = null,
                    TransactionDate = today,
                    Description = description,
                    Reference = movement.Reference,
                    CurrencyCode = "BDT",
                    Status = JournalVoucherStatus.Posted,
                    CreatedById = actor.UserId.Value,
                    Lines = lines
                };
                var posting = new JournalPosting
                {
                    Id = postingId,
                    OrganizationId = movement.OrganizationId,
                    JournalVoucherId = voucherId,
                    PostingDate = today,
                    PostedAt = DateTimeOffset.UtcNow,
                    PostedById = actor.UserId.Value,
                    IdempotencyKey = movement.IdempotencyKey,
                    Entries = lines.Select(line => new JournalLedgerEntry
                    {
                        OrganizationId = movement.OrganizationId,
                        JournalPostingId = postingId,
                        JournalVoucherLineId = line.Id,
                        ChartOfAccountId = line.ChartOfAccountId,
                        Side = line.Side,
                        Amount = line.Amount,
                        Description = line.Description
                    }).ToList()
                };
                voucher.Posting = posting;
                db.JournalVouchers.Add(voucher);
            }
            else if (movement.ValuationAmount > 0 &&
                     movement.Type is InventoryStockMovementType.Issue or
                         InventoryStockMovementType.AdjustmentDecrease or
                         InventoryStockMovementType.SupplierReturn)
            {
                var voucherId = Guid.NewGuid();
                var postingId = Guid.NewGuid();
                var description = $"Inventory consumption {movement.Reference}";
                var lines = new[]
                {
                    new JournalVoucherLine
                    {
                        Id = Guid.NewGuid(),
                        OrganizationId = movement.OrganizationId,
                        JournalVoucherId = voucherId,
                        ChartOfAccountId = consumptionAccount!.Id,
                        Side = JournalEntrySide.Debit,
                        Amount = movement.ValuationAmount,
                        Description = description
                    },
                    new JournalVoucherLine
                    {
                        Id = Guid.NewGuid(),
                        OrganizationId = movement.OrganizationId,
                        JournalVoucherId = voucherId,
                        ChartOfAccountId = inventoryAccount.Id,
                        Side = JournalEntrySide.Credit,
                        Amount = movement.ValuationAmount,
                        Description = description
                    }
                };
                var voucher = new JournalVoucher
                {
                    Id = voucherId,
                    OrganizationId = movement.OrganizationId,
                    BranchId = null,
                    TransactionDate = today,
                    Description = description,
                    Reference = movement.Reference,
                    CurrencyCode = "BDT",
                    Status = JournalVoucherStatus.Posted,
                    CreatedById = actor.UserId.Value,
                    Lines = lines
                };
                var posting = new JournalPosting
                {
                    Id = postingId,
                    OrganizationId = movement.OrganizationId,
                    JournalVoucherId = voucherId,
                    PostingDate = today,
                    PostedAt = DateTimeOffset.UtcNow,
                    PostedById = actor.UserId.Value,
                    IdempotencyKey = movement.IdempotencyKey,
                    Entries = lines.Select(line => new JournalLedgerEntry
                    {
                        OrganizationId = movement.OrganizationId,
                        JournalPostingId = postingId,
                        JournalVoucherLineId = line.Id,
                        ChartOfAccountId = line.ChartOfAccountId,
                        Side = line.Side,
                        Amount = line.Amount,
                        Description = line.Description
                    }).ToList()
                };
                voucher.Posting = posting;
                db.JournalVouchers.Add(voucher);
            }
            if (movement.Type == InventoryStockMovementType.SupplierReceipt &&
                movement.PurchaseOrderLineId.HasValue &&
                movement.DestinationLocationId.HasValue)
            {
                var purchaseLine = await db.InventoryPurchaseOrderLines
                    .Include(x => x.Item)
                    .SingleOrDefaultAsync(
                        x => x.Id == movement.PurchaseOrderLineId.Value,
                        cancellationToken);
                if (purchaseLine is not null)
                {
                    var unitCost = purchaseLine.UnitPrice > 0
                        ? purchaseLine.UnitPrice
                        : purchaseLine.Item?.UnitCost ?? movement.UnitCost;
                    movement.UnitCost = unitCost;
                    movement.ValuationAmount = decimal.Round(unitCost * movement.Quantity, 4);
                    var lot = new InventoryValuationLot
                    {
                        OrganizationId = movement.OrganizationId,
                        InventoryItemId = movement.InventoryItemId,
                        StockLocationId = movement.DestinationLocationId,
                        PurchaseOrderLineId = movement.PurchaseOrderLineId,
                        SourceMovementId = movement.Id,
                        Quantity = movement.Quantity,
                        RemainingQuantity = movement.Quantity,
                        UnitCost = unitCost,
                        ValuationAmount = movement.ValuationAmount,
                        ReceivedAt = DateTimeOffset.UtcNow
                    };
                    db.InventoryValuationLots.Add(lot);
                }
            }
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Ok(await ToResponseAsync(movement, cancellationToken));
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The stock movement was resolved by another staff member. Reload the movement list.");
        }
        catch (Exception exception) when (IsSerializationFailure(exception))
        {
            return Conflict("Stock changed concurrently. Reload the balance and try again.");
        }
    }

    [HttpPost("stock-movements/{id:guid}/reject")]
    [Authorize(Policy = PermissionCodes.InventoryStockMovementApprove)]
    public async Task<ActionResult<InventoryStockMovementResponse>> RejectMovement(
        Guid id,
        RejectInventoryStockMovementRequest request,
        CancellationToken cancellationToken)
    {
        if (!actor.UserId.HasValue) return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length > 500)
            return BadRequest("A rejection reason is required and must be at most 500 characters.");

        var movement = await TrackedMovementQuery().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (movement is null) return NotFound();
        try
        {
            movement.Reject(actor.UserId.Value, DateTimeOffset.UtcNow, request.Reason);
            await db.SaveChangesAsync(cancellationToken);
            return Ok(await ToResponseAsync(movement, cancellationToken));
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(exception.Message);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The stock movement was resolved by another staff member. Reload the movement list.");
        }
    }

    private IQueryable<InventoryStockMovement> MovementQuery() =>
        db.InventoryStockMovements.AsNoTracking()
            .Include(x => x.Item)
            .Include(x => x.SourceLocation)
            .Include(x => x.DestinationLocation)
            .Include(x => x.Supplier)
            .Include(x => x.PurchaseOrderLine)
                .ThenInclude(x => x!.PurchaseOrder);

    private IQueryable<InventoryStockMovement> TrackedMovementQuery() =>
        db.InventoryStockMovements
            .Include(x => x.Item)
            .Include(x => x.SourceLocation)
            .Include(x => x.DestinationLocation)
            .Include(x => x.Supplier)
            .Include(x => x.PurchaseOrderLine)
                .ThenInclude(x => x!.PurchaseOrder);

    private async Task<Dictionary<(Guid ItemId, Guid LocationId), decimal>> LoadBalancesAsync(
        Guid? itemId,
        CancellationToken cancellationToken)
    {
        var increases = await db.InventoryStockMovements.AsNoTracking()
            .Where(x => x.Status == InventoryStockMovementStatus.Posted &&
                        x.DestinationLocationId.HasValue &&
                        (!itemId.HasValue || x.InventoryItemId == itemId.Value))
            .GroupBy(x => new { x.InventoryItemId, LocationId = x.DestinationLocationId!.Value })
            .Select(x => new
            {
                x.Key.InventoryItemId,
                x.Key.LocationId,
                Quantity = x.Sum(movement => movement.Quantity)
            })
            .ToListAsync(cancellationToken);
        var decreases = await db.InventoryStockMovements.AsNoTracking()
            .Where(x => x.Status == InventoryStockMovementStatus.Posted &&
                        x.SourceLocationId.HasValue &&
                        (!itemId.HasValue || x.InventoryItemId == itemId.Value))
            .GroupBy(x => new { x.InventoryItemId, LocationId = x.SourceLocationId!.Value })
            .Select(x => new
            {
                x.Key.InventoryItemId,
                x.Key.LocationId,
                Quantity = x.Sum(movement => movement.Quantity)
            })
            .ToListAsync(cancellationToken);

        var balances = new Dictionary<(Guid ItemId, Guid LocationId), decimal>();
        foreach (var movement in increases)
            balances[(movement.InventoryItemId, movement.LocationId)] = movement.Quantity;
        foreach (var movement in decreases)
        {
            var key = (movement.InventoryItemId, movement.LocationId);
            balances[key] = balances.GetValueOrDefault(key) - movement.Quantity;
        }
        return balances;
    }

    private static bool HasValidReferences(
        CreateInventoryStockMovementRequest request,
        out string error)
    {
        var valid = request.Type switch
        {
            InventoryStockMovementType.SupplierReceipt =>
                request.SourceLocationId is null && request.DestinationLocationId.HasValue &&
                request.SupplierId.HasValue,
            InventoryStockMovementType.Issue =>
                request.SourceLocationId.HasValue && request.DestinationLocationId is null &&
                request.SupplierId is null,
            InventoryStockMovementType.Transfer =>
                request.SourceLocationId.HasValue && request.DestinationLocationId.HasValue &&
                request.SourceLocationId != request.DestinationLocationId && request.SupplierId is null,
            InventoryStockMovementType.AdjustmentIncrease =>
                request.SourceLocationId is null && request.DestinationLocationId.HasValue &&
                request.SupplierId is null,
            InventoryStockMovementType.AdjustmentDecrease =>
                request.SourceLocationId.HasValue && request.DestinationLocationId is null &&
                request.SupplierId is null,
            InventoryStockMovementType.SupplierReturn =>
                request.SourceLocationId.HasValue && request.DestinationLocationId is null &&
                request.SupplierId.HasValue,
            InventoryStockMovementType.CustomerReturn =>
                request.SourceLocationId is null && request.DestinationLocationId.HasValue &&
                request.SupplierId is null,
            _ => false
        };
        error = valid
            ? string.Empty
            : "The selected movement type requires different source, destination, or supplier fields.";
        return valid;
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private async Task<IReadOnlyList<InventoryStockMovementResponse>> ToResponsesAsync(
        IReadOnlyCollection<InventoryStockMovement> movements,
        CancellationToken cancellationToken)
    {
        var userDisplayNames = await UserDisplayNameResolver.LoadAsync(
            db,
            movements.Select(movement => movement.ResolvedById),
            cancellationToken);
        return movements.Select(movement => ToResponse(movement) with
        {
            ResolvedByDisplayName = movement.ResolvedById is { } resolvedById
                ? userDisplayNames.GetValueOrDefault(resolvedById)
                : null
        }).ToList();
    }

    private async Task<InventoryStockMovementResponse> ToResponseAsync(
        InventoryStockMovement movement,
        CancellationToken cancellationToken) =>
        (await ToResponsesAsync(new[] { movement }, cancellationToken))[0];

    private static InventoryStockMovementResponse ToResponse(InventoryStockMovement movement) =>
        new(
            movement.Id,
            movement.InventoryItemId,
            movement.Item?.Code ?? string.Empty,
            movement.Item?.Name ?? string.Empty,
            movement.Item?.UnitCode ?? string.Empty,
            movement.Type,
            movement.SourceLocationId,
            movement.SourceLocation?.Name,
            movement.DestinationLocationId,
            movement.DestinationLocation?.Name,
            movement.SupplierId,
            movement.Supplier?.Name,
            movement.PurchaseOrderLineId,
            movement.PurchaseOrderLine?.PurchaseOrder?.Reference,
            InventoryQuantity.Format(movement.Quantity),
            movement.Reference,
            movement.ExternalReference,
            movement.Notes,
            movement.Status,
            movement.RequestedById,
            movement.RequestedAt,
            movement.ResolvedAt,
            movement.ResolvedById,
            movement.RejectionReason,
            movement.Revision,
            InventoryQuantity.Format(movement.UnitCost),
            InventoryQuantity.Format(movement.ValuationAmount));

    private static bool IsSerializationFailure(Exception exception) =>
        exception is PostgresException { SqlState: PostgresErrorCodes.SerializationFailure } ||
        exception is DbUpdateException
        {
            InnerException: PostgresException { SqlState: PostgresErrorCodes.SerializationFailure }
        };

}
