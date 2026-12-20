using System.Data;
using Credora.Api.Authorization;
using Credora.Api.Contracts;
using Credora.Application.Abstractions;
using Credora.Domain.Inventory;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Credora.Api.Controllers;

[ApiController]
[Route("api/v1/inventory")]
public sealed class InventoryPurchaseOrdersController(
    CredoraDbContext db,
    IOrganizationContext organization,
    ICurrentActorContext actor) : ControllerBase
{
    [HttpGet("purchase-orders/paged")]
    [Authorize(Policy = PermissionCodes.InventoryAccess)]
    public async Task<ActionResult<PagedResponse<InventoryPurchaseOrderResponse>>> GetPurchaseOrders(
        [FromQuery] PaginationQuery pagination,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!pagination.IsValid) return BadRequest(PaginationQuery.InvalidMessage);

        var query = db.InventoryPurchaseOrders.AsNoTracking()
            .Include(x => x.Supplier)
            .Include(x => x.Lines)
                .ThenInclude(x => x.Item);
        var totalCount = await query.CountAsync(cancellationToken);
        var orders = await query
            .OrderByDescending(x => x.RequestedAt)
            .ThenBy(x => x.Id)
            .Skip((int)pagination.Offset)
            .Take(pagination.PageSize)
            .ToListAsync(cancellationToken);
        var totals = await LoadReceiptTotalsAsync(
            orders.SelectMany(x => x.Lines).Select(x => x.Id).ToArray(),
            cancellationToken);

        return Ok(new PagedResponse<InventoryPurchaseOrderResponse>(
            orders.Select(x => ToResponse(x, totals)).ToList(),
            pagination.Page,
            pagination.PageSize,
            totalCount));
    }

    [HttpGet("purchase-order-lines/open/paged")]
    [Authorize(Policy = PermissionCodes.InventoryAccess)]
    public async Task<ActionResult<PagedResponse<OpenInventoryPurchaseOrderLineResponse>>> GetOpenLines(
        [FromQuery] PaginationQuery pagination,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!pagination.IsValid) return BadRequest(PaginationQuery.InvalidMessage);

        var lineReceipts = db.InventoryPurchaseOrderLines.AsNoTracking()
            .Where(x => x.PurchaseOrder!.Status == InventoryPurchaseOrderStatus.Approved &&
                        x.PurchaseOrder.Supplier!.IsActive &&
                        x.Item!.IsActive)
            .Select(line => new
            {
                Line = line,
                Pending = db.InventoryStockMovements.AsNoTracking()
                    .Where(x => x.PurchaseOrderLineId == line.Id &&
                                x.Status == InventoryStockMovementStatus.PendingApproval)
                    .Sum(x => (decimal?)x.Quantity) ?? 0m,
                Received = db.InventoryStockMovements.AsNoTracking()
                    .Where(x => x.PurchaseOrderLineId == line.Id &&
                                x.Status == InventoryStockMovementStatus.Posted)
                    .Sum(x => (decimal?)x.Quantity) ?? 0m
            });
        var openLines = lineReceipts.Where(x => x.Line.Quantity > x.Pending + x.Received);
        var totalCount = await openLines.CountAsync(cancellationToken);
        var rows = await openLines
            .OrderBy(x => x.Line.PurchaseOrder!.RequestedAt)
            .ThenBy(x => x.Line.Id)
            .Skip((int)pagination.Offset)
            .Take(pagination.PageSize)
            .Select(x => new
            {
                x.Line.Id,
                x.Line.PurchaseOrderId,
                PurchaseOrderReference = x.Line.PurchaseOrder!.Reference,
                SupplierId = x.Line.PurchaseOrder.SupplierId,
                SupplierName = x.Line.PurchaseOrder.Supplier!.Name,
                x.Line.InventoryItemId,
                ItemCode = x.Line.Item!.Code,
                ItemName = x.Line.Item.Name,
                UnitCode = x.Line.Item.UnitCode,
                RemainingQuantity = x.Line.Quantity - x.Pending - x.Received
            })
            .ToListAsync(cancellationToken);
        var lines = rows.Select(x => new OpenInventoryPurchaseOrderLineResponse(
            x.Id,
            x.PurchaseOrderId,
            x.PurchaseOrderReference,
            x.SupplierId,
            x.SupplierName,
            x.InventoryItemId,
            x.ItemCode,
            x.ItemName,
            x.UnitCode,
            InventoryQuantity.Format(x.RemainingQuantity))).ToList();

        return Ok(new PagedResponse<OpenInventoryPurchaseOrderLineResponse>(
            lines,
            pagination.Page,
            pagination.PageSize,
            totalCount));
    }

    [HttpPost("purchase-orders")]
    [Authorize(Policy = PermissionCodes.InventoryPurchaseOrderRecord)]
    public async Task<ActionResult<InventoryPurchaseOrderResponse>> CreatePurchaseOrder(
        CreateInventoryPurchaseOrderRequest request,
        CancellationToken cancellationToken)
    {
        if (!organization.OrganizationId.HasValue) return BadRequest("X-Organization-Id is required.");
        if (!actor.UserId.HasValue) return Unauthorized();
        if (request.IdempotencyKey == Guid.Empty || request.SupplierId == Guid.Empty ||
            request.Lines is null || request.Lines.Count is < 1 or > 50)
            return BadRequest("A supplier, idempotency key, and between one and fifty order lines are required.");

        var notes = NormalizeOptional(request.Notes);
        if (notes?.Length > 500) return BadRequest("Purchase order notes cannot exceed 500 characters.");

        var parsedLines = new List<(Guid ItemId, decimal Quantity, decimal UnitPrice)>(request.Lines.Count);
        foreach (var line in request.Lines)
        {
            if (line.InventoryItemId == Guid.Empty ||
                !InventoryQuantity.TryParse(line.Quantity, out var quantity) ||
                quantity <= 0m)
                return BadRequest("Each order line must have an active item and positive quantity with at most four decimal places.");
            if (!InventoryQuantity.TryParse(line.UnitPrice, out var unitPrice) ||
                unitPrice < 0m)
                return BadRequest("Each order line must have a non-negative unit price with at most four decimal places.");
            parsedLines.Add((line.InventoryItemId, quantity, unitPrice));
        }
        if (parsedLines.Select(x => x.ItemId).Distinct().Count() != parsedLines.Count)
            return BadRequest("An inventory item can appear only once in a purchase order.");

        var supplier = await db.Suppliers.SingleOrDefaultAsync(
            x => x.Id == request.SupplierId && x.IsActive,
            cancellationToken);
        if (supplier is null) return BadRequest("Select an active supplier in this organization.");
        var itemIds = parsedLines.Select(x => x.ItemId).ToArray();
        var items = await db.InventoryItems
            .Where(x => itemIds.Contains(x.Id) && x.IsActive)
            .ToDictionaryAsync(x => x.Id, cancellationToken);
        if (items.Count != itemIds.Length)
            return BadRequest("Select active inventory items in this organization.");

        var existing = await db.InventoryPurchaseOrders.AsNoTracking()
            .Include(x => x.Supplier)
            .Include(x => x.Lines)
                .ThenInclude(x => x.Item)
            .SingleOrDefaultAsync(x => x.IdempotencyKey == request.IdempotencyKey, cancellationToken);
        if (existing is not null)
        {
            if (MatchesRequest(existing, request.SupplierId, actor.UserId.Value, notes, parsedLines))
            {
                var totals = await LoadReceiptTotalsAsync(
                    existing.Lines.Select(x => x.Id).ToArray(),
                    cancellationToken);
                return Ok(ToResponse(existing, totals));
            }
            return Conflict("This purchase order request key has already been used.");
        }

        var order = new InventoryPurchaseOrder
        {
            OrganizationId = organization.OrganizationId.Value,
            SupplierId = supplier.Id,
            IdempotencyKey = request.IdempotencyKey,
            Reference = $"PO-{Guid.NewGuid():N}".ToUpperInvariant(),
            Notes = notes,
            RequestedById = actor.UserId.Value,
            RequestedAt = DateTimeOffset.UtcNow,
            Supplier = supplier,
            Lines = parsedLines.Select(line => new InventoryPurchaseOrderLine
            {
                OrganizationId = organization.OrganizationId.Value,
                InventoryItemId = line.ItemId,
                Quantity = line.Quantity,
                UnitPrice = line.UnitPrice,
                LineAmount = decimal.Round(line.Quantity * line.UnitPrice, 4),
                Item = items[line.ItemId]
            }).ToList()
        };
        db.InventoryPurchaseOrders.Add(order);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            return Conflict("The purchase order could not be recorded. Retry with the same idempotency key.");
        }

        return Ok(ToResponse(order, new Dictionary<Guid, (decimal Pending, decimal Received)>()));
    }

    [HttpPost("purchase-orders/{id:guid}/approve")]
    [Authorize(Policy = PermissionCodes.InventoryPurchaseOrderApprove)]
    public async Task<ActionResult<InventoryPurchaseOrderResponse>> ApprovePurchaseOrder(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (!actor.UserId.HasValue) return Unauthorized();
        await using var transaction = await db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);
        try
        {
            var order = await TrackedOrderQuery().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
            if (order is null) return NotFound();
            if (order.Status != InventoryPurchaseOrderStatus.PendingApproval)
                return Conflict("Only a pending purchase order can be approved.");
            if (order.RequestedById == actor.UserId.Value)
                return Conflict("A different staff member must approve the purchase order.");
            if (order.Supplier is null || !order.Supplier.IsActive ||
                order.Lines.Any(x => x.Item is null || !x.Item.IsActive))
                return Conflict("The supplier or an item is no longer active.");

            order.Approve(actor.UserId.Value, DateTimeOffset.UtcNow);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Ok(ToResponse(order, new Dictionary<Guid, (decimal Pending, decimal Received)>()));
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The purchase order was resolved by another staff member. Reload the order list.");
        }
        catch (Exception exception) when (IsSerializationFailure(exception))
        {
            return Conflict("The purchase order changed concurrently. Reload the order list and try again.");
        }
    }

    [HttpPost("purchase-orders/{id:guid}/reject")]
    [Authorize(Policy = PermissionCodes.InventoryPurchaseOrderApprove)]
    public async Task<ActionResult<InventoryPurchaseOrderResponse>> RejectPurchaseOrder(
        Guid id,
        RejectInventoryPurchaseOrderRequest request,
        CancellationToken cancellationToken)
    {
        if (!actor.UserId.HasValue) return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length > 500)
            return BadRequest("A rejection reason is required and must be at most 500 characters.");

        var order = await TrackedOrderQuery().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (order is null) return NotFound();
        try
        {
            order.Reject(actor.UserId.Value, DateTimeOffset.UtcNow, request.Reason);
            await db.SaveChangesAsync(cancellationToken);
            return Ok(ToResponse(order, new Dictionary<Guid, (decimal Pending, decimal Received)>()));
        }
        catch (InvalidOperationException exception)
        {
            return Conflict(exception.Message);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("The purchase order was resolved by another staff member. Reload the order list.");
        }
    }

    private IQueryable<InventoryPurchaseOrder> TrackedOrderQuery() =>
        db.InventoryPurchaseOrders
            .Include(x => x.Supplier)
            .Include(x => x.Lines)
                .ThenInclude(x => x.Item);

    private async Task<Dictionary<Guid, (decimal Pending, decimal Received)>> LoadReceiptTotalsAsync(
        Guid[] lineIds,
        CancellationToken cancellationToken)
    {
        if (lineIds.Length == 0) return [];
        var grouped = await db.InventoryStockMovements.AsNoTracking()
            .Where(x => x.PurchaseOrderLineId.HasValue &&
                        lineIds.Contains(x.PurchaseOrderLineId.Value) &&
                        x.Status != InventoryStockMovementStatus.Rejected)
            .GroupBy(x => new { LineId = x.PurchaseOrderLineId!.Value, x.Status })
            .Select(x => new { x.Key.LineId, x.Key.Status, Quantity = x.Sum(y => y.Quantity) })
            .ToListAsync(cancellationToken);
        var totals = new Dictionary<Guid, (decimal Pending, decimal Received)>();
        foreach (var item in grouped)
        {
            var current = totals.GetValueOrDefault(item.LineId);
            totals[item.LineId] = item.Status switch
            {
                InventoryStockMovementStatus.PendingApproval => (current.Pending + item.Quantity, current.Received),
                InventoryStockMovementStatus.Posted => (current.Pending, current.Received + item.Quantity),
                _ => current
            };
        }
        return totals;
    }

    private static InventoryPurchaseOrderResponse ToResponse(
        InventoryPurchaseOrder order,
        IReadOnlyDictionary<Guid, (decimal Pending, decimal Received)> receiptTotals) =>
        new(
            order.Id,
            order.SupplierId,
            order.Supplier?.Code ?? string.Empty,
            order.Supplier?.Name ?? string.Empty,
            order.Reference,
            order.Notes,
            order.Status,
            order.RequestedById,
            order.RequestedAt,
            order.ResolvedAt,
            order.ResolvedById,
            order.RejectionReason,
            order.Revision,
            order.Lines
                .OrderBy(x => x.Item?.Code)
                .Select(line =>
                {
                    var totals = receiptTotals.GetValueOrDefault(line.Id);
                    return new InventoryPurchaseOrderLineResponse(
                        line.Id,
                        line.InventoryItemId,
                        line.Item?.Code ?? string.Empty,
                        line.Item?.Name ?? string.Empty,
                        line.Item?.UnitCode ?? string.Empty,
                        InventoryQuantity.Format(line.Quantity),
                        InventoryQuantity.Format(line.UnitPrice),
                        InventoryQuantity.Format(line.LineAmount),
                        InventoryQuantity.Format(totals.Pending),
                        InventoryQuantity.Format(totals.Received),
                        InventoryQuantity.Format(Math.Max(0m, line.Quantity - totals.Pending - totals.Received)));
                })
                .ToList());

    private static bool MatchesRequest(
        InventoryPurchaseOrder existing,
        Guid supplierId,
        Guid requesterId,
        string? notes,
        IReadOnlyCollection<(Guid ItemId, decimal Quantity, decimal UnitPrice)> lines) =>
        existing.SupplierId == supplierId &&
        existing.RequestedById == requesterId &&
        existing.Notes == notes &&
        existing.Lines.Count == lines.Count &&
        existing.Lines.All(existingLine =>
            lines.Any(requestedLine =>
                requestedLine.ItemId == existingLine.InventoryItemId &&
                requestedLine.Quantity == existingLine.Quantity &&
                requestedLine.UnitPrice == existingLine.UnitPrice));

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool IsSerializationFailure(Exception exception) =>
        exception is PostgresException { SqlState: PostgresErrorCodes.SerializationFailure } ||
        exception is DbUpdateException
        {
            InnerException: PostgresException { SqlState: PostgresErrorCodes.SerializationFailure }
        };
}
